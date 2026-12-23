using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Anthropocene.Simulation
{
    // A disposable boundary object. It is never saved or exposed to a player policy.
    public sealed class PreparedTurn
    {
        internal readonly WorldState World;
        internal readonly int Turn;
        internal readonly double StartDays;
        internal readonly TurnHorizon Horizon;
        internal readonly CalendarBoundaryStamp CalendarStamp;
        internal readonly List<Order> Orders = new List<Order>();
        internal readonly List<string> OrderReceipts = new List<string>();
        internal readonly List<string> Rejections = new List<string>();
        internal readonly List<DecisionTrace> Traces = new List<DecisionTrace>();
        internal readonly HashSet<int> AutomatedCamps = new HashSet<int>();
        internal readonly HashSet<int> AbandoningVillages = new HashSet<int>();
        internal readonly Dictionary<int, TurnNeeds> Needs = new Dictionary<int, TurnNeeds>();
        // Frozen resident fishery work for the horizon resource resolver. This
        // is preparation state only; it is not saved, observed, or fingerprinted.
        internal readonly Dictionary<int, FishingPlan> FishingPlans = new Dictionary<int, FishingPlan>();
        // Value-rule production order per automated camp (WP3b). Transient: never saved,
        // observed or fingerprinted; absent for manual camps and under the Uniform rule.
        internal readonly Dictionary<int, ProductionOrder> ProductionOrders = new Dictionary<int, ProductionOrder>();
        // The exact DemandControl allocation used to compile each automatic intent.
        // Transient diagnostic data only: never saved, observed, or read by resolution.
        internal readonly Dictionary<int, DemandController.Allocation> DemandAllocations = new Dictionary<int, DemandController.Allocation>();
        internal CampPlacement Placement;
        // The same-turn trade handshake (WP8): agreed from the committed boundary,
        // settled at the opening of the economy phase. Transient: never saved.
        internal TradePlan Trade = TradePlan.Empty;
        internal double TradeMilliseconds;
        // Transient Perform Expedition plans and preflight reports for this turn (WP3).
        internal readonly Dictionary<int, ExpeditionPlan> ExpeditionPlans = new Dictionary<int, ExpeditionPlan>();
        internal readonly List<ExpeditionReport> ExpeditionPreflightReports = new List<ExpeditionReport>();
        internal readonly HashSet<int> SanitizeStaleExpeditionPolicies = new HashSet<int>();
        // Transient Chalcolithic Slice B raid plans frozen at preparation (before Move).
        internal List<RaidPlan> Raids = new List<RaidPlan>();
        // Transient Chalcolithic Slice C political handshake plan frozen at preparation (before CampPlacement/Trade).
        internal PolityPlan Polities = PolityPlan.Empty;

        internal PreparedTurn(WorldState world)
        {
            World = world; Turn = world.Turn; StartDays = world.Days;
            Horizon = TurnHorizon.Next(world);
            CalendarStamp = SmoothCalendar.Stamp(world);
        }
    }

    public sealed class TurnNeeds
    {
        public int Camp, Residents, LinkedPopulation, FoodConsumers;
        // Goods this camp agreed to deliver after production (by CraftGood; null without exports, Docs/Trade.md).
        internal double[] Exports;
        public double OpeningCampFood, OpeningAnimalFood, ConsumptionRequired, ConsumptionTarget, ReserveTarget, ReserveFillTarget, GrowthFoodTarget, FoodTarget;
        // Useful demand per good at preparation. Diagnostic only (Tools/NeolithicCraftValidation): no simulation pass reads it,
        // so it is filled only while ResolutionMetrics.CaptureCraftWorkDiagnostics is on, and is empty otherwise.
        public readonly Dictionary<CraftGood, double> Goods = new Dictionary<CraftGood, double>();
        public double PlantFeedstock, PlantFeedstockGap, AnimalFeedstock, AnimalFeedstockGap;
        // The part of the feedstock above that covers this turn's clothing requirement (paid ahead of the reserve refill).
        public double PlantClothingFeedstock, AnimalClothingFeedstock;
        // Diagnostic prototype only (DemandController.KernelSplitDiagnostic): the
        // Elder committed this clothing feedstock ahead of meals. False otherwise.
        internal bool ProtectedClothing;
        internal Dictionary<CraftGood, double> Production;
        internal HousingMaterialPlan Housing;
        // The camp's Value-rule production order, fixed for the turn (WP3b); null otherwise.
        internal ProductionOrder Order;
    }

    // A pure WEGO placement pass. Preparation and resolution use exactly the
    // same collision result, so an economic forecast never targets a site that
    // the camp ultimately fails to enter. No world positions are changed here.
    internal sealed class CampPlacement
    {
        public readonly Dictionary<int, int> Destinations = new Dictionary<int, int>();
        public readonly HashSet<int> Blocked = new HashSet<int>();

        public static CampPlacement Resolve(WorldState world, IEnumerable<Order> orders)
        {
            using var profile = PhaseProfile.Scope("Placement");
            var result = new CampPlacement();
            foreach (var camp in world.Camps.OrderBy(c => c.Id)) result.Destinations[camp.Id] = camp.Tile;
            foreach (var order in orders.Where(o => o.Destination >= 0).OrderBy(o => o.Entity))
                if (result.Destinations.ContainsKey(order.Entity)) result.Destinations[order.Entity] = order.Destination;
            // A camp that already occupies a tile wins, then the lowest ID.
            // Rolling losers back may block another mover, so repeat to a fixed
            // point. Every iteration can only cancel an intended move.
            // The same rule enforces the minimum spacing between resolved
            // destinations: of two camps closer than the spacing where at least
            // one moved, a stayer wins, then the lower ID keeps its move.
            // Pre-existing sub-spacing pairs may stay; only movers are rolled back.
            int spacing = SubsistenceClaims.MobileSpacing(world.Config);
            var camps = world.Camps.OrderBy(c => c.Id).ToArray();
            // Spacing conflicts are local: a pair can conflict only when its destinations lie within spacing - 1 hexes.
            // Each sweep visits the rows in camp-ID order and, within a row, its later camps in ID order, exactly as the
            // all-pairs sweep did, but enumerates only the camps whose current destination is near the row's camp (an index
            // of destination tiles, updated on every rollback). Work is O(camps x hexes within spacing) per sweep.
            var at = new Dictionary<int, List<int>>();   // destination tile -> indices into camps
            void Place(int index, int tile) { if (!at.TryGetValue(tile, out var list)) at[tile] = list = new List<int>(1); list.Add(index); }
            for (int i = 0; i < camps.Length; i++) Place(i, result.Destinations[camps[i].Id]);
            var index = new Dictionary<int, int>(); for (int i = 0; i < camps.Length; i++) index[camps[i].Id] = i;
            void RollBack(Camp loser)
            {
                int i = index[loser.Id], from = result.Destinations[loser.Id];
                at[from].Remove(i); Place(i, loser.Tile);
                result.Destinations[loser.Id] = loser.Tile;
                result.Blocked.Add(loser.Id);
            }
            var near = new List<int>();
            bool changed;
            do
            {
                changed = false; PhaseProfile.Count("Placement.Passes");
                foreach (var group in world.Camps.GroupBy(c => result.Destinations[c.Id]).OrderBy(g => g.Key).Where(g => g.Count() > 1).ToArray())
                {
                    var winner = group.OrderBy(c => c.Tile == group.Key ? 0 : 1).ThenBy(c => c.Id).First();
                    foreach (var loser in group.Where(c => c != winner).OrderBy(c => c.Id))
                        if (result.Destinations[loser.Id] != loser.Tile)
                        {
                            RollBack(loser);
                            changed = true;
                        }
                }
                if (spacing > 1)
                    for (int i = 0; i < camps.Length; i++)
                    {
                        Camp a = camps[i]; int from = i + 1;
                        while (true)
                        {
                            // The later camps whose destination is within spacing of a's current destination, in ID order.
                            int da = result.Destinations[a.Id]; near.Clear();
                            foreach (int tile in world.Map.Radius(da, spacing - 1))
                                if (at.TryGetValue(tile, out var here))
                                    foreach (int j in here) if (j >= from && world.Map.Distance(da, tile) < spacing) near.Add(j);
                            near.Sort();
                            PhaseProfile.Count("Placement.PairsChecked", near.Count);
                            bool aRolledBack = false;
                            foreach (int j in near)
                            {
                                Camp b = camps[j];
                                bool aMoved = da != a.Tile, bMoved = result.Destinations[b.Id] != b.Tile;
                                if (!aMoved && !bMoved) continue;
                                // A stayer wins; between two movers the lower ID (a) keeps its move.
                                var loser = !bMoved ? a : b;
                                RollBack(loser);
                                changed = true;
                                // a's destination changed: its remaining pairs are taken from its new destination.
                                if (loser == a) { from = j + 1; aRolledBack = true; break; }
                            }
                            if (!aRolledBack) break;
                        }
                    }
            } while (changed);
            return result;
        }
    }

    internal readonly struct CampPolicies : IEquatable<CampPolicies>
    {
        public readonly FissionPolicy Fission;
        public readonly ImmigrationPolicy Immigration;
        public readonly CivicFocus CivicFocus;
        public readonly MartialFocus MartialFocus;
        public readonly SecurityPosture SecurityPosture;
        public readonly TributeResponsePosture TributePosture;
        public readonly bool RequireMutualPolityConsent;
        public CampPolicies(FissionPolicy fission, ImmigrationPolicy immigration, CivicFocus civicFocus,
            MartialFocus martialFocus = MartialFocus.Auto, SecurityPosture securityPosture = SecurityPosture.Normal,
            TributeResponsePosture tributePosture = TributeResponsePosture.Auto, bool requireMutualPolityConsent = false)
        {
            Fission = fission; Immigration = immigration; CivicFocus = civicFocus;
            MartialFocus = martialFocus; SecurityPosture = securityPosture;
            TributePosture = tributePosture; RequireMutualPolityConsent = requireMutualPolityConsent;
        }
        public static CampPolicies From(Camp c) => new CampPolicies(c.FissionPolicy, c.ImmigrationPolicy, c.CivicFocus, c.MartialFocus, c.SecurityPosture, c.TributePosture, c.RequireMutualPolityConsent);
        public bool Equals(CampPolicies other) => Fission == other.Fission && Immigration == other.Immigration && CivicFocus == other.CivicFocus && MartialFocus == other.MartialFocus && SecurityPosture == other.SecurityPosture && TributePosture == other.TributePosture && RequireMutualPolityConsent == other.RequireMutualPolityConsent;
        public override bool Equals(object obj) => obj is CampPolicies other && Equals(other);
        public override int GetHashCode() => ((int)Fission * 1024) ^ ((int)Immigration * 256) ^ ((int)CivicFocus * 64) ^ ((int)MartialFocus * 16) ^ ((int)SecurityPosture * 8) ^ ((int)TributePosture * 2) ^ (RequireMutualPolityConsent ? 1 : 0);
        public static bool operator ==(CampPolicies a, CampPolicies b) => a.Equals(b);
        public static bool operator !=(CampPolicies a, CampPolicies b) => !a.Equals(b);
    }

    internal sealed class DraftIntent
    {
        public int Camp, Tile, Departing;
        public bool Abandoning;
        public FissionPolicy FissionPolicy;
        public ImmigrationPolicy ImmigrationPolicy;
        public CivicFocus CivicFocus;
        public MartialFocus MartialFocus;
        public SecurityPosture SecurityPosture;
        public TributeResponsePosture TributePosture;
        public bool RequireMutualPolityConsent;
        public ulong PolityStamp;
        public Order Order;
        public ProductionOrder Production;
        public FishingAccessPlan FishingAccess;
        public DemandController.Allocation DemandAllocation;
        public ExpeditionPlan ExpeditionPlan;
    }

    // An automatic economic intent with the Value-rule production order that
    // came out of the same planning pass (null under Uniform or when abandoning).
    internal sealed class AutomaticPlan
    {
        public Order Order;
        public ProductionOrder Production;
        public FishingAccessPlan FishingAccess;
        public DemandController.Allocation DemandAllocation;
        public ExpeditionPlan ExpeditionPlan;
    }

    // Planning done while the human player thinks. Never saved, never part of
    // an observation, and only advisory: Prepare re-validates every key.
    public sealed class PlanningDraft
    {
        public readonly WorldState World;
        public readonly int Turn;
        public readonly double Days;
        private readonly CalendarBoundaryStamp calendarStamp;
        public readonly int ExcludedPlayer;
        public readonly PlanningResult Ai;
        internal TradePlan Trade = TradePlan.Empty;
        internal PolityPlan Polities = PolityPlan.Empty;
        internal readonly Dictionary<int, DraftIntent> Intents = new Dictionary<int, DraftIntent>();
        internal PlanningDraft(WorldState world, int excludedPlayer, PlanningResult ai)
        {
            World = world; Turn = world.Turn; Days = world.Days; ExcludedPlayer = excludedPlayer; Ai = ai;
            calendarStamp = SmoothCalendar.Stamp(world);
        }
        public bool Matches(WorldState world) => ReferenceEquals(World, world) && Turn == world.Turn && Days == world.Days && calendarStamp.Equals(SmoothCalendar.Stamp(world));
    }

    public static class TurnPlanner
    {
        internal static bool IsPolicyOrder(OrderKind kind)
            => kind == OrderKind.FissionPolicy || kind == OrderKind.ImmigrationPolicy || kind == OrderKind.CivicFocus
               || kind == OrderKind.MartialFocus || kind == OrderKind.SecurityPosture
               || kind == OrderKind.TributePosture;

        internal static bool IsDiplomaticOrder(OrderKind kind)
            => kind == OrderKind.ProposeConfederacy || kind == OrderKind.ProposePatronage
               || kind == OrderKind.DemandTribute || kind == OrderKind.RenegotiateOrSecede
               || kind == OrderKind.IssueDirective || kind == OrderKind.AnnexOrSubjugate;

        private static Dictionary<int, CampPolicies> EffectivePolicies(WorldState world, IEnumerable<Order> orders)
        {
            var result = new Dictionary<int, CampPolicies>(world.Camps.Count);
            foreach (var camp in world.Camps) result[camp.Id] = CampPolicies.From(camp);
            bool civicEnabled = CivicGovernance.Enabled(world.Config);
            bool warfareEnabled = WarfareEconomy.Enabled(world.Config);
            bool politiesEnabled = PolityEconomy.Enabled(world.Config);
            foreach (var order in orders.Where(o => o != null && IsPolicyOrder(o.Kind)).OrderBy(o => o.Entity).ThenBy(o => (int)o.Kind))
            {
                if (!result.TryGetValue(order.Entity, out var current)) continue;
                if (order.Kind == OrderKind.FissionPolicy && order.Target >= 0 && order.Target <= (int)FissionPolicy.Encourage)
                    result[order.Entity] = new CampPolicies((FissionPolicy)order.Target, current.Immigration, current.CivicFocus, current.MartialFocus, current.SecurityPosture, current.TributePosture, current.RequireMutualPolityConsent);
                else if (civicEnabled && order.Kind == OrderKind.ImmigrationPolicy && order.Target >= 0 && order.Target <= (int)ImmigrationPolicy.Restricted)
                    result[order.Entity] = new CampPolicies(current.Fission, (ImmigrationPolicy)order.Target, current.CivicFocus, current.MartialFocus, current.SecurityPosture, current.TributePosture, current.RequireMutualPolityConsent);
                else if (civicEnabled && order.Kind == OrderKind.CivicFocus && order.Target >= 0 && order.Target <= (int)CivicFocus.Centralized)
                    result[order.Entity] = new CampPolicies(current.Fission, current.Immigration, (CivicFocus)order.Target, current.MartialFocus, current.SecurityPosture, current.TributePosture, current.RequireMutualPolityConsent);
                else if (warfareEnabled && order.Kind == OrderKind.MartialFocus && order.Target >= 0 && order.Target <= (int)MartialFocus.Martial)
                    result[order.Entity] = new CampPolicies(current.Fission, current.Immigration, current.CivicFocus, (MartialFocus)order.Target, current.SecurityPosture, current.TributePosture, current.RequireMutualPolityConsent);
                else if (warfareEnabled && order.Kind == OrderKind.SecurityPosture && order.Target >= 0 && order.Target <= (int)SecurityPosture.MartialAusterity)
                    result[order.Entity] = new CampPolicies(current.Fission, current.Immigration, current.CivicFocus, current.MartialFocus, (SecurityPosture)order.Target, current.TributePosture, current.RequireMutualPolityConsent);
                else if (politiesEnabled && order.Kind == OrderKind.TributePosture && order.Target >= 0 && order.Target <= (int)TributeResponsePosture.Exit)
                    result[order.Entity] = new CampPolicies(current.Fission, current.Immigration, current.CivicFocus, current.MartialFocus, current.SecurityPosture, (TributeResponsePosture)order.Target, order.Population == 1);
            }
            return result;
        }

        public static PreparedTurn Prepare(WorldState world, IReadOnlyDictionary<int, List<Order>> submitted,
            IEnumerable<DecisionTrace> traces = null, PhaseExecution execution = null)
            => Prepare(world, submitted, traces, execution, null);

        // A draft is advisory: an intent is reused only when the world stamp and
        // the camp's effective tile and abandoning flag match this preparation.
        // Every other input to the intent is the committed world itself.
        public static PreparedTurn Prepare(WorldState world, IReadOnlyDictionary<int, List<Order>> submitted,
            IEnumerable<DecisionTrace> traces, PhaseExecution execution, PlanningDraft draft)
        {
            if (world == null || submitted == null) throw new ArgumentNullException(world == null ? nameof(world) : nameof(submitted));
            SmoothCalendar.RequireCurrentBoundary(world);
            using var profile = PhaseProfile.Scope("Prepare");
            TurnDiagnostics.For(world);
            if (world.Resources != null || ExpeditionEconomy.Enabled(world)) MaterialAccessIndex.For(world);
            var prepared = new PreparedTurn(world);
            if (traces != null) prepared.Traces.AddRange(traces.OrderBy(t => t.Player));
            var index = new PlanningIndex(world);
            var validateScope = PhaseProfile.Scope("Validate");
            foreach (var camp in world.Camps.GroupBy(c => c.Player).OrderBy(g => g.Key).Select(g => g.OrderBy(c => c.Id).First()))
            {
                if (!submitted.TryGetValue(camp.Player, out var orders)) continue;
                // Validation reads the order-rule view: the same filtered tiles, entities, economy
                // constraints and masks as the AI's observation, without the knowledge, forecasts
                // and settlement detail no order rule reads (AgentObservation, forValidation).
                var observation = new AgentObservationBuilder().BuildForValidation(world, camp.Player, index);
                foreach (var group in orders.Where(o => o != null).GroupBy(o => o.Entity).OrderBy(g => g.Key))
                {
                    // A camp may carry one ordinary order, up to one diplomatic order (mutually exclusive with LaunchRaid),
                    // and at most one policy order per distinct policy kind.
                    var ordinary = group.Where(o => !IsPolicyOrder(o.Kind) && !IsDiplomaticOrder(o.Kind)).ToArray();
                    var diplomatic = group.Where(o => IsDiplomaticOrder(o.Kind)).OrderBy(o => (int)o.Kind).ToArray();
                    var policies = group.Where(o => IsPolicyOrder(o.Kind)).OrderBy(o => (int)o.Kind).ToArray();
                    bool raidAndDiplomatic = diplomatic.Length > 0 && ordinary.Any(o => o.Kind == OrderKind.LaunchRaid);
                    if (ordinary.Length > 1 || diplomatic.Length > 1 || raidAndDiplomatic || policies.GroupBy(o => o.Kind).Any(g => g.Count() > 1)) { prepared.Rejections.Add("Rejected conflicting orders for " + group.Key); continue; }
                    foreach (var order in ordinary.Concat(diplomatic).Concat(policies))
                    {
                        string error = OrderRules.Validate(observation, order);
                        prepared.OrderReceipts.Add(camp.Player + ":" + order + ":" + (error ?? "accepted"));
                        if (error != null) prepared.Rejections.Add("Rejected " + order.Entity + ": " + error);
                        else prepared.Orders.Add(order.Copy());
                    }
                }
            }
            validateScope.Dispose();
            if (PolityEconomy.Enabled(world))
                using (PhaseProfile.Scope("Polities.Plan"))
                    prepared.Polities = PolityEconomy.Plan(world, prepared.Orders, execution);
            IEnumerable<Order> placementOrders = prepared.Polities != null && prepared.Polities.ExitMoves.Count > 0
                ? prepared.Orders.Concat(prepared.Polities.ExitOrdersForPlacement())
                : (IEnumerable<Order>)prepared.Orders;
            prepared.Placement = CampPlacement.Resolve(world, placementOrders);
            if (PolityEconomy.Enabled(world))
                PolityEconomy.ReconcileBlockedExits(world, prepared.Polities, prepared.Placement);
            if (WarfareEconomy.Enabled(world))
                prepared.Raids = WarfareEconomy.PlanRaids(world, prepared.Orders, prepared.Polities);
            foreach (var camp in world.Camps.Where(c => c.IsVillage))
                if (prepared.Placement.Destinations[camp.Id] != camp.Tile)
                    prepared.AbandoningVillages.Add(camp.Id);
            var aiEconomicRequests = new HashSet<int>(prepared.Orders.Where(o => o.RequestAutomaticEconomy).Select(o => o.Entity));
            var acceptedActions = prepared.Orders.Where(o => o.Kind != OrderKind.Economy && !IsPolicyOrder(o.Kind) && !IsDiplomaticOrder(o.Kind)).ToDictionary(o => o.Entity);
            var acceptedEconomy = prepared.Orders.Where(o => o.Kind == OrderKind.Economy).ToDictionary(o => o.Entity);
            var effectivePolicies = EffectivePolicies(world, prepared.Orders);
            var submittedAutomated = acceptedEconomy.Where(p => p.Value.Economy != null && p.Value.Economy.AutomationTurns != 0)
                .ToDictionary(p => p.Key, p => p.Value);
            var automated = world.Camps.Where(c => c.Population > 0 &&
                (c.EconomyAutomationTurns != 0 || aiEconomicRequests.Contains(c.Id) || submittedAutomated.ContainsKey(c.Id)) &&
                CultivationEconomy.EconomyEnabled(world, c) &&
                (!acceptedEconomy.ContainsKey(c.Id) || submittedAutomated.ContainsKey(c.Id)))
                .OrderBy(c => c.Id).ToArray();
            // Each forecast owns a private camp preview and reads only the
            // committed world plus prewarmed indexes. Evaluate in parallel,
            // then append accepted intents in stable camp-ID order.
            bool useDraft = draft != null && draft.Matches(world);
            bool reuseDraftTrade = useDraft
                && PolityPlan.TradeModifiersEqual(draft.Polities, prepared.Polities)
                && PolityPlan.TributeExportsEqual(draft.Polities, prepared.Polities)
                && GovernanceTradeInputsEqual(draft.Polities, prepared.Polities);
            var diagnostics = TurnDiagnostics.For(world);
            // The handshake reads the committed world plus bilateral polity modifiers/tribute reserves,
            // so a matching draft's trade plan is reused iff modifiers and tribute exports match exactly.
            var tradeTimer = System.Diagnostics.Stopwatch.StartNew();
            prepared.Trade = reuseDraftTrade ? draft.Trade : Trade.Plan(world, execution, prepared.Polities);
            prepared.TradeMilliseconds = tradeTimer.Elapsed.TotalMilliseconds;
            var trade = prepared.Trade;
            var polities = prepared.Polities;
            var fishingAccess = BuildFishingAccessPlans(world, world.Camps, prepared.Placement,
                prepared.Horizon, useDraft ? draft.Intents : null);
            var intentsScope = PhaseProfile.Scope("Intents");
            var automaticOrders = (execution ?? new PhaseExecution()).Map(automated, camp =>
            {
                int effectiveTile = prepared.Placement.Destinations[camp.Id];
                bool abandoning = prepared.AbandoningVillages.Contains(camp.Id);
                int departing = acceptedActions.TryGetValue(camp.Id, out var campAct) && campAct.Kind == OrderKind.Dispatch ? campAct.Population : 0;
                var policies = effectivePolicies[camp.Id];
                ulong polityStamp = polities != null ? polities.StampOf(camp.Id) : 0UL;
                bool hasSubmitted = submittedAutomated.TryGetValue(camp.Id, out var submittedOrder);
                if (!hasSubmitted && reuseDraftTrade && draft.Intents.TryGetValue(camp.Id, out var cached) &&
                    cached.Tile == effectiveTile && cached.Abandoning == abandoning &&
                    cached.Departing == departing &&
                    cached.FissionPolicy == policies.Fission &&
                    cached.ImmigrationPolicy == policies.Immigration &&
                    cached.CivicFocus == policies.CivicFocus &&
                    cached.MartialFocus == policies.MartialFocus &&
                    cached.SecurityPosture == policies.SecurityPosture &&
                    cached.TributePosture == policies.TributePosture &&
                    cached.RequireMutualPolityConsent == policies.RequireMutualPolityConsent &&
                    cached.PolityStamp == polityStamp)
                {
                    Interlocked.Increment(ref diagnostics.DraftIntentsReused);
                    // Reconciliation belongs to this prepared turn, never to
                    // the reusable draft displayed while the player plans.
                    bool construction = cached.Production?.HasInfrastructure == true;
                    return new AutomaticPlan { Order = cached.Order.Copy(), Production = construction ? cached.Production.CopyForPreparation() : cached.Production,
                        FishingAccess = fishingAccess.TryGetValue(camp.Id, out var cachedAccess) ? cachedAccess : null,
                        DemandAllocation = construction ? cached.DemandAllocation?.CopyForPreparation() : cached.DemandAllocation,
                        ExpeditionPlan = cached.ExpeditionPlan?.Copy() };
                }
                if (useDraft) Interlocked.Increment(ref diagnostics.DraftIntentsRecomputed);
                fishingAccess.TryGetValue(camp.Id, out var access);
                return AutomaticIntent(world, camp, effectiveTile, abandoning, index, trade, access, policies, hasSubmitted ? submittedOrder.Economy : null, departing, polities);
            });
            intentsScope.Dispose();
            Dictionary<int, ExpeditionPlan> automatedExpeditions = null;
            for (int i = 0; i < automated.Length; i++)
            {
                var camp = automated[i]; var order = automaticOrders[i].Order;
                if (automaticOrders[i].Production != null) prepared.ProductionOrders[camp.Id] = automaticOrders[i].Production;
                if (automaticOrders[i].DemandAllocation != null) prepared.DemandAllocations[camp.Id] = automaticOrders[i].DemandAllocation;
                if (automaticOrders[i].ExpeditionPlan != null)
                {
                    automatedExpeditions ??= new Dictionary<int, ExpeditionPlan>();
                    automatedExpeditions[camp.Id] = automaticOrders[i].ExpeditionPlan;
                }
                prepared.AutomatedCamps.Add(camp.Id);
                if (submittedAutomated.TryGetValue(camp.Id, out var submittedOrder))
                {
                    submittedOrder.Economy = order.Economy;
                    continue;
                }
                prepared.Orders.Add(order);
                acceptedEconomy.Add(camp.Id, order);
                prepared.OrderReceipts.Add(camp.Player + ":automation:" + order + ":accepted");
            }
            // Group and index once before bounded per-camp forecasts. The
            // accepted action is the only possible positional order for an
            // existing hunter, and no world position changes during Prepare.
            var huntersByCamp = world.Hunters.GroupBy(h => h.SourceCamp)
                .ToDictionary(g => g.Key, g => g.OrderBy(h => h.Id).ToArray());
            if (ExpeditionEconomy.Enabled(world))
                ExpeditionEconomy.PreparePlans(world, prepared, acceptedActions, acceptedEconomy, effectivePolicies,
                    automatedExpeditions, huntersByCamp, (c, t, tr, p) => PlanningCampAt(c, t, tr, p, prepared.Polities), index);
            var camps = world.Camps.OrderBy(c => c.Id).ToArray();
            TurnNeeds[] needsResults;
            using (PhaseProfile.Scope("Needs"))
                needsResults = (execution ?? new PhaseExecution()).Map(camps, c =>
                    ComputeNeeds(world, c, prepared, acceptedActions, acceptedEconomy, huntersByCamp, effectivePolicies));
            for (int i = 0; i < camps.Length; i++)
            {
                var camp = camps[i];
                if (ExpeditionEconomy.Enabled(world)
                    && prepared.ExpeditionPlans.TryGetValue(camp.Id, out var expPlan)
                    && expPlan != null && expPlan.Crew > 0)
                {
                    var planningCamp = PlanningCampAt(camp, prepared.Placement.Destinations[camp.Id], prepared.Trade, effectivePolicies[camp.Id], prepared.Polities);
                    if (ExpeditionEconomy.ReconcilePlanWithNeeds(world, planningCamp, expPlan, needsResults[i], out bool expCancelled))
                    {
                        if (expCancelled)
                        {
                            prepared.ExpeditionPlans.Remove(camp.Id);
                            prepared.ExpeditionPreflightReports.Add(ExpeditionEconomy.ReportFromPlan(expPlan, 0, 0, 0, 0, 0));
                        }
                        needsResults[i] = ComputeNeeds(world, camp, prepared, acceptedActions, acceptedEconomy, huntersByCamp, effectivePolicies);
                    }
                }
                prepared.Needs[camp.Id] = needsResults[i];
                prepared.DemandAllocations.TryGetValue(camp.Id, out var allocation);
                ReconcileInfrastructure(needsResults[i], allocation);
            }
            foreach (var camp in camps.Where(c => FishingEconomy.FeatureEnabled(world, c)))
            {
                fishingAccess.TryGetValue(camp.Id, out var access);
                var intent = acceptedEconomy.TryGetValue(camp.Id, out var economyOrder)
                    ? economyOrder.Economy : EconomicIntent.From(camp);
                int fishers = Math.Max(0, intent?.Assignments?.Where(a => a != null && a.Role == WorkforceRoles.Fisher)
                    .Sum(a => a.Population) ?? 0);
                int residents = prepared.Needs.TryGetValue(camp.Id, out var need) ? need.Residents : camp.Population;
                fishers = Math.Min(Math.Max(0, residents), fishers);
                var planningCamp = PlanningCampAt(camp, prepared.Placement.Destinations[camp.Id], trade, effectivePolicies[camp.Id], prepared.Polities);
                double fishingTools = Math.Max(0, planningCamp.Inventory.FishingTools);
                bool departing = prepared.Placement.Destinations[camp.Id] != camp.Tile;
                prepared.FishingPlans[camp.Id] = FishingEconomy.PreparePlan(world, camp, access,
                    fishers, fishingTools, prepared.Horizon.Days, departing, residents);
            }
            return prepared;
        }

        // Movement and automation occupy different pass slots. An explicit
        // economic order owns the economic slot; an explicit Move, NoOp, or
        // Dispatch does not suppress automation. Shared by Prepare and Draft
        // so both run literally the same code. Pure over the committed world.
        private static AutomaticPlan AutomaticIntent(WorldState world, Camp camp, int effectiveTile, bool abandoning,
            PlanningIndex index, TradePlan trade, FishingAccessPlan fishingAccess, CampPolicies policies, EconomicIntent overrideSettings = null, int departing = 0, PolityPlan polities = null)
        {
            using var profile = PhaseProfile.Scope("Intent");
            var planningCamp = PlanningCampAt(camp, effectiveTile, trade, policies, polities);
            if (departing > 0 && ExpeditionEconomy.Enabled(world))
            {
                if (ReferenceEquals(planningCamp, camp)) planningCamp = camp.WithPrivateInventory();
                planningCamp.Population = Math.Max(0, camp.Population - departing);
                planningCamp.Workforce = new PopulationLedger
                {
                    Assignments = camp.Workforce.Assignments
                        .Select(a => new PopulationAssignment { Role = a.Role, Population = a.Population }).ToList()
                };
                planningCamp.Workforce.Normalize(planningCamp.Population);
            }
            var settings = overrideSettings != null ? overrideSettings.Copy() : EconomicIntent.From(camp);
            if (overrideSettings == null && CultivationEconomy.HusbandryEnabled(camp) &&
                HerdingTooling.DomesticAnimals(world, camp) > 0)
                settings.ManagedBreedingIntensity = ManagedBreedingPolicy.Recommend(world, camp, effectiveTile, index);
            bool expeditionEnabled = ExpeditionEconomy.Enabled(world);
            int maxExpeditionCrewPercent = ExpeditionEconomy.MaxCrewPercent(world);
            var expeditionSites = expeditionEnabled ? ExpeditionEconomy.LegalSites(world, planningCamp, index) : Array.Empty<ExpeditionSite>();
            settings.Expedition = ExpeditionEconomy.SanitizePolicy(settings.Expedition, expeditionEnabled, maxExpeditionCrewPercent, expeditionSites);
            // Relocating a village abandons field work for this turn. The
            // automated intent can use the prior cohort as gatherers;
            // manual assignments remain the player's responsibility.
            ProductionOrder production = null;
            DemandController.Allocation demandAllocation = null;
            EconomicIntent intent;
            bool allowExpeditionPlan = !abandoning && effectiveTile == camp.Tile;
            using (PhaseProfile.Scope("Allocator")) intent = abandoning ? settings.Copy()
                : EconomicAllocationStrategy.Plan(world, planningCamp, settings, fishingAccess, out production, out demandAllocation, index, allowExpeditionPlan);
            if (abandoning)
            {
                intent.Assignments.Clear();
                intent.Labor = null;
                intent.Focus = -1;
            }
            var constraints = new EconomicConstraints
            {
                ExpeditionEnabled = expeditionEnabled,
                MaxExpeditionCrewPercent = maxExpeditionCrewPercent,
                ExpeditionSites = expeditionSites,
                LivestockEnabled=LivestockEconomy.Enabled(world),LivestockSpecies=world.Config.Species.Select(s=>s.Id).ToArray(),
                PastureEnabled=PastureEconomy.Enabled(world),
                PastureTiles=PastureEconomy.Enabled(world)?PastureEconomy.Reachable(world,camp,index.VisibleCached(camp.Player)).Keys.Where(t=>t!=camp.Tile).ToArray():Array.Empty<int>(),
                SubsistenceEnabled = SubsistenceClaims.Enabled(world),
                Agriculture = CultivationEconomy.Enabled(camp), Husbandry = CultivationEconomy.HusbandryEnabled(camp),
                FishingEnabled = FishingEconomy.FeatureEnabled(world, camp),
                StewardEnabled = CivicGovernance.StewardAvailable(world, camp),
                WarfareEnabled = WarfareEconomy.Enabled(world),
                Population = planningCamp.Population,
                Captives = Math.Min(planningCamp.Population, Math.Max(0, planningCamp.Captives)),
                Technologies = camp.People.NeolithicTechnologies.ToArray(),
                FocusTiles = CultivationEconomy.Footprint(world, planningCamp).ToArray()
            };
            intent.Expedition = ExpeditionEconomy.SanitizePolicy(intent.Expedition, constraints.ExpeditionEnabled, constraints.MaxExpeditionCrewPercent, constraints.ExpeditionSites);
            string error = EconomicIntents.Validate(constraints, intent);
            if (error != null) throw new InvalidOperationException("Invalid automatic economic plan: " + error);
            return new AutomaticPlan { Order = new Order(OrderKind.Economy, camp.Id) { Economy = intent },
                Production = production, FishingAccess = fishingAccess, DemandAllocation = ResolutionMetrics.CaptureDemandAllocations ? demandAllocation : null,
                ExpeditionPlan = demandAllocation?.ExpeditionPlan };
        }

        private static Dictionary<int, FishingAccessPlan> BuildFishingAccessPlans(WorldState world,
            IEnumerable<Camp> camps, CampPlacement placement, TurnHorizon horizon,
            IReadOnlyDictionary<int, DraftIntent> reusable = null)
        {
            var result = new Dictionary<int, FishingAccessPlan>();
            if (!world.Config.NeolithicFishingEnabled) return result;
            var eligible = camps.Where(camp => FishingEconomy.FeatureEnabled(world, camp))
                .OrderBy(camp => camp.Id).ToArray();
            if (eligible.Length == 0) return result;
            var cache = new FishingAccessCache(world);
            foreach (var camp in eligible)
            {
                int tile = placement.Destinations.TryGetValue(camp.Id, out int acceptedTile) ? acceptedTile : camp.Tile;
                bool abandoning = camp.IsVillage && tile != camp.Tile;
                int residents = Math.Max(0, camp.Population);
                FishingAccessPlan access = null;
                if (reusable != null && reusable.TryGetValue(camp.Id, out var draft) &&
                    draft.Tile == tile && draft.Abandoning == abandoning && draft.FishingAccess != null)
                {
                    var candidate = draft.FishingAccess;
                    if (candidate.CampId == camp.Id && candidate.CampTile == tile &&
                        candidate.Residents == residents && candidate.StartDays == horizon.StartDays &&
                        candidate.HorizonDays == horizon.Days)
                        access = candidate;
                }
                result[camp.Id] = access ?? FishingEconomy.BuildAccess(world, camp, tile,
                    residents, horizon.StartDays, horizon.Days, cache);
            }
            return result;
        }

        // Touch every lazily created world-attached cache on the calling
        // (UI) thread so a worker draft only reads them. See the audit in
        // Docs/ValueModelImplementationPlan.md WP1.
        public static void Prewarm(WorldState world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            TurnDiagnostics.For(world);
            if (world.Resources != null || ExpeditionEconomy.Enabled(world)) MaterialAccessIndex.For(world);
            if (CopperEconomy.Enabled(world.Config)) TradeCorridorIndex.For(world);
            var map = world.Map;
            foreach (var camp in world.Camps) { var people = camp.People; var gatherers = camp.GathererPopulation; }
        }

        // Runs the AI policies (excluding the human player) and the automatic
        // Economy intents that would result if the excluded player issued no
        // orders. Reads only the committed world; nothing is written to it.
        public static PlanningDraft Draft(WorldState world, int excludedPlayer, PhaseExecution execution = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            using var profile = PhaseProfile.Scope("Draft");
            Prewarm(world);
            var ai = AiPlanning.Decide(world, execution, excludedPlayer);
            var orders = ai.Orders.OrderBy(p => p.Key).SelectMany(p => p.Value).Where(o => o != null).ToArray();
            var effectivePolicies = EffectivePolicies(world, orders);
            var polities = PolityEconomy.Enabled(world)
                ? PolityEconomy.Plan(world, orders, execution)
                : PolityPlan.Empty;
            IEnumerable<Order> placementOrders = polities.ExitMoves.Count > 0
                ? orders.Concat(polities.ExitOrdersForPlacement())
                : (IEnumerable<Order>)orders;
            var placement = CampPlacement.Resolve(world, placementOrders);
            if (PolityEconomy.Enabled(world))
                PolityEconomy.ReconcileBlockedExits(world, polities, placement);
            var abandoning = new HashSet<int>();
            foreach (var camp in world.Camps.Where(c => c.IsVillage))
                if (placement.Destinations[camp.Id] != camp.Tile) abandoning.Add(camp.Id);
            var requests = new HashSet<int>(orders.Where(o => o.RequestAutomaticEconomy).Select(o => o.Entity));
            var explicitEconomy = new HashSet<int>(orders.Where(o => o.Kind == OrderKind.Economy).Select(o => o.Entity));
            var automated = world.Camps.Where(c => c.Population > 0 &&
                (c.EconomyAutomationTurns != 0 || requests.Contains(c.Id)) &&
                CultivationEconomy.EconomyEnabled(world, c) && !explicitEconomy.Contains(c.Id))
                .OrderBy(c => c.Id).ToArray();
            var index = new PlanningIndex(world);
            var trade = Trade.Plan(world, execution, polities);
            var fishingAccess = BuildFishingAccessPlans(world, world.Camps, placement, TurnHorizon.Next(world));
            var intentsScope = PhaseProfile.Scope("Intents");
            var departingByCamp = new Dictionary<int, int>();
            foreach (var o in orders)
                if (o.Kind == OrderKind.Dispatch && o.Population > 0)
                    departingByCamp[o.Entity] = o.Population;
            var results = (execution ?? new PhaseExecution()).Map(automated, camp =>
            {
                int tile = placement.Destinations[camp.Id]; bool abandon = abandoning.Contains(camp.Id);
                int departing = departingByCamp.TryGetValue(camp.Id, out int dep) ? dep : 0;
                var policies = effectivePolicies[camp.Id];
                fishingAccess.TryGetValue(camp.Id, out var access);
                var plan = AutomaticIntent(world, camp, tile, abandon, index, trade, access, policies, null, departing, polities);
                return new DraftIntent { Camp = camp.Id, Tile = tile, Departing = departing, Abandoning = abandon,
                    FissionPolicy = policies.Fission, ImmigrationPolicy = policies.Immigration, CivicFocus = policies.CivicFocus,
                    MartialFocus = policies.MartialFocus, SecurityPosture = policies.SecurityPosture,
                    TributePosture = policies.TributePosture, RequireMutualPolityConsent = policies.RequireMutualPolityConsent,
                    PolityStamp = polities.StampOf(camp.Id),
                    Order = plan.Order, Production = plan.Production, FishingAccess = plan.FishingAccess, DemandAllocation = plan.DemandAllocation,
                    ExpeditionPlan = plan.ExpeditionPlan };
            });
            intentsScope.Dispose();
            var draft = new PlanningDraft(world, excludedPlayer, ai) { Trade = trade, Polities = polities };
            foreach (var result in results) draft.Intents[result.Camp] = result;
            return draft;
        }

        // Compilation reserves the inputs; the prepared physical forecast is the
        // final output commitment. Retain the original grant in diagnostics so a
        // reduction is visible rather than reported as successfully delivered work.
        internal static void ReconcileInfrastructure(TurnNeeds needs, DemandController.Allocation allocation)
        {
            var order = needs?.Order;
            if (order?.HasInfrastructure != true || needs.Production == null) return;
            foreach (var good in NeolithicProduction.InfrastructureGoods)
            {
                double authorized = NeolithicProduction.InfrastructureDemand(order, good);
                if (!(authorized > 0)) continue;
                double output = Math.Min(authorized, Math.Max(0, needs.Production.TryGetValue(good, out double q) ? q : 0));
                if (output >= authorized - 1e-9) continue;
                order.Cap(good, output);
                NeolithicProduction.SetInfrastructureDemand(order, good, output);
                if (allocation != null) foreach (var request in allocation.Requests.Where(r => r.Good == good))
                { request.Granted = Math.Min(request.Granted, output); request.Unmet = "prepared production capacity"; }
            }
        }

        private static TurnNeeds ComputeNeeds(WorldState world, Camp camp, PreparedTurn prepared,
            IReadOnlyDictionary<int, Order> acceptedActions, IReadOnlyDictionary<int, Order> acceptedEconomy,
            IReadOnlyDictionary<int, Hunter[]> huntersByCamp, IReadOnlyDictionary<int, CampPolicies> effectivePolicies)
        {
            using var profile = PhaseProfile.Scope("Camp");
            var planningCamp = PlanningCampAt(camp, prepared.Placement.Destinations[camp.Id], prepared.Trade, effectivePolicies[camp.Id], prepared.Polities);
            // Dispatch changes who remains a camp resident, but creates no
            // new person. Goods and QoL follow those staying at the camp;
            // the departing cohort follows the hunter provision rules.
            acceptedActions.TryGetValue(camp.Id, out var campAction);
            int departing = campAction?.Kind == OrderKind.Dispatch ? campAction.Population : 0;
            int residents = Math.Max(0, camp.Population - departing);
            int connectedHunters = 0, linkedPopulation = camp.Population;
            if (huntersByCamp.TryGetValue(camp.Id, out var hunters))
                foreach (var hunter in hunters)
                {
                    linkedPopulation += hunter.Population;
                    acceptedActions.TryGetValue(hunter.Id, out var hunterAction);
                    int destination = hunterAction != null && hunterAction.Destination >= 0 ? hunterAction.Destination : hunter.Tile;
                    if (Supply.InRange(world, planningCamp, destination)) connectedHunters += hunter.Population;
                }
            // A Dispatch moves existing residents into a new, connected group;
            // it does not create extra consumers or reduce their biological need.
            int foodConsumers = residents + departing + connectedHunters;
            ExpeditionPlan expPlan = null;
            if (prepared.ExpeditionPlans.TryGetValue(camp.Id, out var plannedExp) && plannedExp != null && plannedExp.Crew > 0)
            {
                expPlan = plannedExp;
                if (expPlan.PaymentParts != null && (expPlan.PaymentParts[0] > 0 || expPlan.PaymentParts[1] > 0 || expPlan.PaymentParts[2] > 0))
                {
                    if (ReferenceEquals(planningCamp, camp)) planningCamp = camp.WithPrivateInventory();
                    planningCamp.PlantFood = Math.Max(0, planningCamp.PlantFood - expPlan.PaymentParts[0]);
                    planningCamp.AnimalFood = Math.Max(0, planningCamp.AnimalFood - expPlan.PaymentParts[1]);
                    planningCamp.AquaticFood = Math.Max(0, planningCamp.AquaticFood - expPlan.PaymentParts[2]);
                }
            }
            double intervals = prepared.Horizon.ReferenceIntervals, years = prepared.Horizon.Years;
            double consumptionRequired = foodConsumers * world.Config.Consumption * intervals;
            TurnResolver.FoodBucketTargets(world, planningCamp, intervals, years, consumptionRequired, planningCamp.Food,
                out double consumptionTarget, out double reserveTarget, out double reserveFillTarget, out double growthFoodTarget);
            double stapleTributeTarget = PolityEconomy.Enabled(world) && planningCamp.PolityObligation != null && !planningCamp.PolityObligation.FamineWaived
                ? Math.Max(0, planningCamp.PolityObligation.StapleFoodTarget) : 0;
            var needs = new TurnNeeds
            {
                Camp = camp.Id, Residents = residents, LinkedPopulation = linkedPopulation,
                FoodConsumers = foodConsumers, OpeningCampFood = planningCamp.Food, OpeningAnimalFood = planningCamp.AnimalFood,
                ConsumptionRequired = consumptionRequired,
                ConsumptionTarget = consumptionTarget, ReserveTarget = reserveTarget,
                ReserveFillTarget = reserveFillTarget, GrowthFoodTarget = growthFoodTarget,
                FoodTarget = consumptionTarget + reserveFillTarget + growthFoodTarget + stapleTributeTarget,
                Exports = (double[])planningCamp.TradeExports?.Clone()
            };
            if (residents > 0 && CultivationEconomy.EconomyEnabled(world, planningCamp))
            {
                var economy = acceptedEconomy.TryGetValue(camp.Id, out var economyOrder) ? economyOrder.Economy : EconomicIntent.From(camp);
                var snapshot = EconomicPlanner.Preview(planningCamp, economy, residents);
                if (expPlan != null && expPlan.PlannedDelivered > 1e-12)
                {
                    if (expPlan.Material == MaterialId.Stone) snapshot.Inventory.Stone += expPlan.PlannedDelivered;
                    else if (expPlan.Material == MaterialId.Clay) snapshot.Inventory.Clay += expPlan.PlannedDelivered;
                    else if (expPlan.Material == MaterialId.Wood) snapshot.Inventory.Wood += expPlan.PlannedDelivered;
                }
                var recipes = NeolithicProduction.Recipes(world.Config);
                var sources = MaterialEconomy.KnownSources(world, snapshot, world.Days);
                prepared.ProductionOrders.TryGetValue(camp.Id, out var order);
                needs.Order = order;
                if (ResolutionMetrics.CaptureCraftWorkDiagnostics)
                    foreach (var recipe in recipes)
                        needs.Goods[recipe.Good] = NeolithicProduction.Priority(snapshot, recipe.Good) > 0
                            ? NeolithicProduction.Demand(world, snapshot, recipe.Good, years, residents, false, false, sources, order) : 0;
                double equipment = new ToolCoverageBudget(world, snapshot, prepared.Horizon).Remaining;
                needs.Production = MaterialEconomy.Forecast(world, snapshot, recipes, prepared.Horizon, equipment, true, residents, false, false, -1, -1, sources, order);
                needs.Housing = MaterialEconomy.PlanHousingMaterials(world, snapshot, recipes, needs.Production, years, world.Days, sources, order);
                needs.PlantFeedstock = needs.Production[CraftGood.Cloth] * world.Config.Neolithic.PlantFoodPerFabricUnit;
                needs.AnimalFeedstock = needs.Production[CraftGood.AnimalFabric];
                // Clothing-need feedstock is paid after this cohort's consumption
                // and ahead of the reserve refill; other feedstock can only
                // substitute inventory above consumption, clothing and reserve.
                var clothing = NeolithicProduction.ClothingNeedFeedstock(world.Config.Neolithic, residents, years,
                    planningCamp.Inventory.Cloth - planningCamp.TradeExport(CraftGood.Cloth) - planningCamp.TributeExport(CraftGood.Cloth),
                    planningCamp.Inventory.AnimalFabric - planningCamp.TradeExport(CraftGood.AnimalFabric) - planningCamp.TributeExport(CraftGood.AnimalFabric),
                    needs.PlantFeedstock, needs.AnimalFeedstock);
                if (order != null && order.ProtectedClothingUnits >= 0)
                {
                    // Diagnostic prototype: the Elder's committed clothing units
                    // (already net of opening textiles), bounded by the forecast.
                    double perCloth = world.Config.Neolithic.PlantFoodPerFabricUnit;
                    double clothUnits = Math.Min(order.ProtectedClothingUnits, Math.Max(0, needs.Production[CraftGood.Cloth]));
                    double fabricUnits = Math.Min(Math.Max(0, order.ProtectedClothingUnits - clothUnits), Math.Max(0, needs.AnimalFeedstock));
                    clothing = new NeolithicProduction.ClothingFeedstock { Plant = clothUnits * perCloth, Animal = fabricUnits };
                    needs.ProtectedClothing = true;
                }
                // Animal textile need: a herding camp in portable shelter pays its tents' fabric with the clothing,
                // bounded by the planned fabric beyond it.
                if (NeolithicProduction.AnimalTextileNeedApplies(world, snapshot))
                {
                    double tent = NeolithicProduction.PortableShelterFabricNeed(world, snapshot, residents, years, world.Days + years * world.Config.DaysPerYear);
                    clothing.Animal += Math.Min(tent, Math.Max(0, needs.AnimalFeedstock - clothing.Animal));
                }
                needs.PlantClothingFeedstock = clothing.Plant; needs.AnimalClothingFeedstock = clothing.Animal;
                NeolithicProduction.FeedstockGaps(planningCamp.Food, planningCamp.PlantFood, planningCamp.AnimalFood, needs.ConsumptionRequired, needs.ReserveTarget,
                    needs.PlantFeedstock, needs.AnimalFeedstock, clothing, out double plantGap, out double animalGap);
                needs.PlantFeedstockGap = plantGap; needs.AnimalFeedstockGap = animalGap;
            }
            return needs;
        }

        // The camp the planner sees: at its effective tile, with any accepted same-turn
        // policy orders overlaid without mutating the authoritative camp, and holding the
        // stock its confirmed polities and trades leave it plus export claims (Docs/Trade.md).
        private static Camp PlanningCampAt(Camp camp, int tile, TradePlan trade, CampPolicies? policies = null, PolityPlan polities = null)
        {
            var view = PlanningCampAt(camp, tile);
            if (policies.HasValue)
            {
                var p = policies.Value;
                if (view.FissionPolicy != p.Fission || view.ImmigrationPolicy != p.Immigration || view.CivicFocus != p.CivicFocus
                    || view.MartialFocus != p.MartialFocus || view.SecurityPosture != p.SecurityPosture
                    || view.TributePosture != p.TributePosture || view.RequireMutualPolityConsent != p.RequireMutualPolityConsent)
                {
                    if (ReferenceEquals(view, camp)) view = camp.WithPrivateInventory();
                    view.FissionPolicy = p.Fission;
                    view.ImmigrationPolicy = p.Immigration;
                    view.CivicFocus = p.CivicFocus;
                    view.MartialFocus = p.MartialFocus;
                    view.SecurityPosture = p.SecurityPosture;
                    view.TributePosture = p.TributePosture;
                    view.RequireMutualPolityConsent = p.RequireMutualPolityConsent;
                }
            }
            if (polities != null && polities.Changes(camp.Id))
            {
                if (ReferenceEquals(view, camp)) view = camp.WithPrivateInventory();
                PolityPlan.ApplyToPlanningCamp(view, polities);
            }
            if (trade == null || !trade.Changes(camp.Id)) return view;
            if (ReferenceEquals(view, camp)) view = camp.WithPrivateInventory();
            Trade.ApplyToPlanningCamp(view, trade);
            return view;
        }

        private static Camp PlanningCampAt(Camp camp, int tile)
        {
            if (tile == camp.Tile) return camp;
            // Preview makes a private camp object with copied inventory and
            // assignments. Its position may be changed without mutating the
            // authoritative camp or any persisted collection.
            var copy = EconomicPlanner.Preview(camp, EconomicIntent.From(camp), camp.Population);
            copy.Tile = tile;
            copy.Player = camp.Player; copy.SocietyId = camp.SocietyId;
            copy.DeficitTurns = camp.DeficitTurns; copy.DemographicGrowthMultiplier = camp.DemographicGrowthMultiplier;
            copy.GrowthRemainder = camp.GrowthRemainder; copy.Moves = camp.Moves;
            copy.StationaryTurns = camp.StationaryTurns; copy.StationaryYears = camp.StationaryYears;
            copy.IsVillage = camp.IsVillage;
            if (tile != camp.Tile && camp.IsVillage) copy.IsVillage = false;
            CivicGovernance.ReleaseAbandoned(copy);
            return copy;
        }

        private static bool GovernanceTradeInputsEqual(PolityPlan a, PolityPlan b)
        {
            var pa = a?.CapitalShockPosture;
            var pb = b?.CapitalShockPosture;
            int pca = pa?.Count ?? 0;
            int pcb = pb?.Count ?? 0;
            if (pca != pcb) return false;
            if (pca > 0)
            {
                foreach (var pair in pa)
                    if (!pb.TryGetValue(pair.Key, out int other) || other != pair.Value)
                        return false;
            }

            var sa = a?.CapitalRecentShockSeverity;
            var sb = b?.CapitalRecentShockSeverity;
            int sca = sa?.Count ?? 0;
            int scb = sb?.Count ?? 0;
            if (sca != scb) return false;
            if (sca > 0)
            {
                foreach (var pair in sa)
                    if (!sb.TryGetValue(pair.Key, out double other) || Math.Abs(other - pair.Value) > 1e-12)
                        return false;
            }

            var da = a?.SubordinateDirectives;
            var db = b?.SubordinateDirectives;
            int dca = da?.Count ?? 0;
            int dcb = db?.Count ?? 0;
            if (dca != dcb) return false;
            if (dca > 0)
            {
                foreach (var pair in da)
                    if (!db.TryGetValue(pair.Key, out var other) || !pair.Value.Equals(other))
                        return false;
            }
            return true;
        }
    }
}
