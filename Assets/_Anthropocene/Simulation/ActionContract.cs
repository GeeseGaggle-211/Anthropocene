using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    public static class OrderRules
    {
        // Human controls, policies and action masks all consume this filtered contract.
        public static string Validate(AgentObservation o, Order order)
        {
            if (order == null) return "Missing order.";
            var settlement = FindSettlement(o, order.Entity);
            var hunter = settlement == null ? FindHunter(o, order.Entity) : null;
            return Validate(o, order, settlement, hunter);
        }
        internal static SettlementObservation FindSettlement(AgentObservation o, int entityId)
        {
            var list = o.Settlements;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id == entityId) return list[i];
            return null;
        }
        internal static UnitObservation FindHunter(AgentObservation o, int entityId)
        {
            var list = o.Hunters;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id == entityId) return list[i];
            return null;
        }
        internal static string Validate(AgentObservation o, Order order, SettlementObservation settlement, UnitObservation hunter)
        {
            if (order == null) return "Missing order.";
            if (settlement == null && hunter == null) return "Entity is not controlled by this tribe.";
            var source = settlement ?? FindSettlement(o, hunter.SourceCamp);
            if (source == null || source.LinkedPopulation == 0) return "The tribe has no surviving people.";
            int tile = settlement != null ? settlement.Tile : hunter.Tile;
            if (order.Kind == OrderKind.Economy)
            {
                if (order.Target >= 0 || order.Destination >= 0 || order.Population != 0)
                    return "Economic plans cannot bundle movement or dispatch.";
                string economyError = EconomicIntents.Validate(o, settlement, order.Economy);
                if (economyError != null) return economyError;
                if (order.Economy?.Assignments != null)
                {
                    int retinue = 0, stewards = 0;
                    for (int i = 0; i < order.Economy.Assignments.Count; i++)
                    {
                        var a = order.Economy.Assignments[i];
                        if (a == null) continue;
                        if (a.Role == WorkforceRoles.Retinue) retinue += a.Population;
                        else if (a.Role == WorkforceRoles.Steward) stewards += a.Population;
                    }
                    if (!o.WarfareEnabled && retinue > 0)
                        return "Retinue assignments require Chalcolithic warfare to be enabled.";
                    if (settlement != null && (o.WarfareEnabled || settlement.Captives > 0) && stewards + retinue > settlement.FreePopulation)
                        return "Free-only workforce roles cannot exceed the settlement's free population.";
                }
                return null;
            }
            if (order.Economy != null) return "Economic payload requires an economic order.";
            if (order.Kind == OrderKind.FissionPolicy)
                return settlement == null || order.Target < 0 || order.Target > (int)FissionPolicy.Encourage || order.Destination >= 0 || order.Population != 0 ? "A fission policy must name Neutral, Discourage or Encourage for a settlement." : null;
            if (order.Kind == OrderKind.ImmigrationPolicy)
                return !o.CivicGovernanceEnabled ? "Immigration policy requires civic governance."
                    : settlement == null || order.Target < 0 || order.Target > (int)ImmigrationPolicy.Restricted || order.Destination >= 0 || order.Population != 0
                        ? "An immigration policy must name Neutral, Open or Restricted for a settlement." : null;
            if (order.Kind == OrderKind.CivicFocus)
                return !o.CivicGovernanceEnabled ? "Civic focus requires civic governance."
                    : settlement == null || order.Target < 0 || order.Target > (int)CivicFocus.Centralized || order.Destination >= 0 || order.Population != 0
                        ? "A civic focus must name Auto, Communal or Centralized for a settlement." : null;
            if (order.Kind == OrderKind.MartialFocus)
                return !o.WarfareEnabled ? "Martial focus requires Chalcolithic warfare."
                    : settlement == null || order.Target < 0 || order.Target > (int)MartialFocus.Martial || order.Destination >= 0 || order.Population != 0
                        ? "A martial focus must name Auto, Conciliatory or Martial for a settlement." : null;
            if (order.Kind == OrderKind.SecurityPosture)
                return !o.WarfareEnabled ? "Security posture requires Chalcolithic warfare."
                    : settlement == null || order.Target < 0 || order.Target > (int)SecurityPosture.MartialAusterity || order.Destination >= 0 || order.Population != 0
                        ? "A security posture must name Normal, Alert or MartialAusterity for a settlement." : null;
            if (order.Kind == OrderKind.LaunchRaid)
            {
                if (!o.WarfareEnabled) return "Raiding requires Chalcolithic warfare.";
                if (settlement == null) return "Only a settlement can launch a raid.";
                if (order.Destination != -1 || order.Population != 0)
                    return "LaunchRaid cannot include movement or dispatch.";
                if (settlement.FreePopulation < o.MinimumCamp)
                    return "Launching a raid requires at least the minimum free camp population.";
                if (settlement.RaidTargetCamps == null || Array.IndexOf(settlement.RaidTargetCamps, order.Target) < 0)
                    return "Raid target is not a known reachable foreign settlement.";
                return null;
            }
            if (order.Kind == OrderKind.TributePosture)
            {
                if (!o.PolitiesEnabled) return "Tribute posture requires Chalcolithic polities.";
                if (settlement == null) return "Only a settlement can set a tribute posture.";
                if (order.Destination != -1) return "Tribute posture cannot include movement.";
                if (order.Target < 0 || order.Target > (int)TributeResponsePosture.Exit || order.Population < 0 || order.Population > 1)
                    return "Tribute posture must specify a valid posture (0..4) and mutual consent flag (0..1).";
                return null;
            }
            if (order.Kind == OrderKind.ProposeConfederacy)
            {
                if (!o.PolitiesEnabled) return "Confederacy proposals require Chalcolithic polities.";
                if (settlement == null) return "Only a settlement can propose a Confederacy.";
                if (order.Destination != -1) return "ProposeConfederacy cannot include movement.";
                if (order.Population < 0 || order.Population > 1)
                    return "ProposeConfederacy must specify a valid crisis aid flag (0..1).";
                if (settlement.OverlordCamp >= 0)
                    return "A subordinate settlement cannot form or join a Confederacy.";
                if (settlement.ConfederacyId > 0 && settlement.ConfederacyMembers != null && settlement.ConfederacyMembers.Length >= o.MaxConfederacyMembers)
                    return "The Confederacy has reached its maximum member limit.";
                if (settlement.PolityConfederacyTargets == null || Array.IndexOf(settlement.PolityConfederacyTargets, order.Target) < 0)
                    return "Confederacy target is not an eligible known foreign settlement within range.";
                return null;
            }
            if (order.Kind == OrderKind.ProposePatronage)
            {
                if (!o.PolitiesEnabled) return "Patronage proposals require Chalcolithic polities.";
                if (settlement == null) return "Only a settlement can propose Patronage.";
                if (order.Destination != -1) return "ProposePatronage cannot include movement.";
                if (order.Population < 0 || order.Population > 2)
                    return "ProposePatronage must specify a valid mode (0=Offer, 1=Offer+Copper, 2=RequestClient).";
                if (settlement.PolityPatronageTargets == null || Array.IndexOf(settlement.PolityPatronageTargets, order.Target) < 0)
                    return "Patronage target is not an eligible known foreign settlement within range.";
                int subCount = settlement.Subordinates != null ? settlement.Subordinates.Length : 0;
                if (order.Population == 0 || order.Population == 1)
                {
                    if (settlement.OverlordCamp >= 0)
                        return "A subordinate settlement cannot offer patronage.";
                    if (subCount >= o.MaxTributariesPerOverlord)
                        return "Settlement has reached its maximum tributary limit.";
                }
                else
                {
                    if (settlement.OverlordCamp >= 0 || subCount > 0 || settlement.ConfederacyId != 0)
                        return "Only an independent non-confederated settlement with no subordinates can request a patron.";
                }
                return null;
            }
            if (order.Kind == OrderKind.DemandTribute)
            {
                if (!o.PolitiesEnabled) return "Coercive tribute demands require Chalcolithic polities.";
                if (settlement == null) return "Only a settlement can demand tribute.";
                if (order.Destination != -1) return "DemandTribute cannot include movement.";
                if (order.Population < 0 || order.Population > 14)
                    return "DemandTribute must encode a valid tribute form (0..4) and tier (0..2).";
                if (!settlement.CanProjectCoercion)
                    return "Settlement cannot project sufficient coercive force to demand tribute.";
                if (settlement.OverlordCamp >= 0)
                    return "A subordinate settlement cannot demand tribute.";
                PolityTributeTarget entry = null;
                if (settlement.PolityTributeTargets != null)
                {
                    for (int i = 0; i < settlement.PolityTributeTargets.Length; i++)
                    {
                        if (settlement.PolityTributeTargets[i] != null && settlement.PolityTributeTargets[i].Camp == order.Target)
                        {
                            entry = settlement.PolityTributeTargets[i];
                            break;
                        }
                    }
                }
                if (entry == null)
                    return "Tribute target is not an eligible known foreign settlement within coercion range.";
                int form = order.Population / 3;
                if ((entry.AllowedFormMask & (1 << form)) == 0)
                    return "Requested tribute form exceeds corridor range for this target.";
                return null;
            }
            if (order.Kind == OrderKind.RenegotiateOrSecede)
            {
                if (!o.PolitiesEnabled) return "Polity renegotiation or secession requires Chalcolithic polities.";
                if (settlement == null) return "Only a settlement can renegotiate or secede.";
                if (order.Destination != -1) return "RenegotiateOrSecede cannot include movement.";
                if (order.Population < 0 || order.Population > 2)
                    return "RenegotiateOrSecede must specify a valid mode (0=Secede/Leave/Release, 1=Renegotiate/Ease, 2=Enforce).";
                bool isOverlord = settlement.OverlordCamp >= 0 && order.Target == settlement.OverlordCamp;
                bool isSubordinate = false;
                if (settlement.Subordinates != null)
                {
                    for (int i = 0; i < settlement.Subordinates.Length; i++)
                    {
                        if (settlement.Subordinates[i] != null && settlement.Subordinates[i].Camp == order.Target)
                        {
                            isSubordinate = true;
                            break;
                        }
                    }
                }
                bool isConfAnchor = settlement.ConfederacyId > 0 && settlement.ConfederacyAnchorCamp >= 0 && order.Target == settlement.ConfederacyAnchorCamp;
                if (isSubordinate)
                    return null;
                if (isOverlord)
                    return order.Population == 2 ? "Only an overlord can enforce tribute on a subordinate." : null;
                if (isConfAnchor)
                    return order.Population == 0 ? null : "Confederacy renegotiation only supports leaving (mode 0).";
                return "RenegotiateOrSecede target must be the settlement's overlord, a subordinate, or its Confederacy anchor.";
            }
            if (order.Kind == OrderKind.IssueDirective)
            {
                if (!o.GovernanceEnabled) return "Governance directives require Chalcolithic governance.";
                if (settlement == null) return "Only a settlement can issue a subordinate directive.";
                if (order.Destination != -1) return "IssueDirective cannot include movement.";
                if (order.Population < 0 || order.Population > (int)SubordinateDirective.TributeFocus)
                    return "IssueDirective must specify a valid directive (0..4).";
                GovernanceDirectiveTarget entry = null;
                if (settlement.GovernanceDirectiveTargets != null)
                {
                    for (int i = 0; i < settlement.GovernanceDirectiveTargets.Length; i++)
                    {
                        if (settlement.GovernanceDirectiveTargets[i] != null && settlement.GovernanceDirectiveTargets[i].Camp == order.Target)
                        {
                            entry = settlement.GovernanceDirectiveTargets[i];
                            break;
                        }
                    }
                }
                if (entry == null)
                    return "Directive target is not an eligible active subordinate.";
                if ((entry.AllowedDirectiveMask & (1 << order.Population)) == 0)
                    return "Requested directive is not permitted for this subordinate pact.";
                return null;
            }
            if (order.Kind == OrderKind.AnnexOrSubjugate)
            {
                if (!o.GovernanceEnabled) return "Annexation or subjugation requires Chalcolithic governance.";
                if (settlement == null) return "Only a settlement can annex or subjugate another settlement.";
                if (order.Destination != -1) return "AnnexOrSubjugate cannot include movement.";
                if (order.Population < 0 || order.Population > (int)ConquestMode.ConquerHarshSubjugate)
                    return "AnnexOrSubjugate must specify a valid conquest mode (0..3).";
                if (settlement.OverlordCamp >= 0)
                    return "A subordinate settlement cannot annex or subjugate another settlement.";
                if (order.Population == (int)ConquestMode.PeacefulAnnex)
                {
                    if (!settlement.CanDirectAnnexCivicGate)
                        return "Direct annexation requires TokensAndAccounting, sufficient CivicComplexity, and staffed Stewards.";
                    if (settlement.GovernancePeacefulAnnexTargets == null
                        || Array.IndexOf(settlement.GovernancePeacefulAnnexTargets, order.Target) < 0)
                        return "Peaceful annexation target is not an eligible loyal subordinate within corridor range and bandwidth.";
                    return null;
                }
                if (!settlement.CanProjectCoercion)
                    return "Settlement cannot project sufficient coercive force to launch a conquest campaign.";
                GovernanceConquestTarget entry = null;
                if (settlement.GovernanceConquestTargets != null)
                {
                    for (int i = 0; i < settlement.GovernanceConquestTargets.Length; i++)
                    {
                        if (settlement.GovernanceConquestTargets[i] != null && settlement.GovernanceConquestTargets[i].Camp == order.Target)
                        {
                            entry = settlement.GovernanceConquestTargets[i];
                            break;
                        }
                    }
                }
                if (entry == null)
                    return "Conquest target is not an eligible known foreign settlement within coercion range.";
                if ((entry.AllowedModeMask & (1 << order.Population)) == 0)
                    return "Requested conquest mode is not permitted for this target.";
                return null;
            }
            if (order.Kind == OrderKind.FoundColony)
            {
                if (!o.ColonizationEnabled) return "Colony founding requires Chalcolithic colonization.";
                if (settlement == null) return "Only a settlement can found a colony.";
                if (order.Destination != -1) return "FoundColony cannot include movement.";
                if (order.Population < 0 || order.Population > (int)ColonyCharter.IntegratedCore)
                    return "FoundColony must specify a valid charter (0=AutonomousClient, 1=IntegratedCore).";
                if (settlement.OverlordCamp >= 0)
                    return "A subordinate settlement cannot found a colony.";
                ColonySiteTarget site = null;
                if (settlement.ColonyTargets != null)
                {
                    for (int i = 0; i < settlement.ColonyTargets.Length; i++)
                    {
                        if (settlement.ColonyTargets[i] != null && settlement.ColonyTargets[i].Tile == order.Target)
                        {
                            site = settlement.ColonyTargets[i];
                            break;
                        }
                    }
                }
                if (site == null)
                    return "Target tile is not an eligible pre-validated colony site.";
                if ((site.AllowedCharterMask & (1 << order.Population)) == 0)
                    return "Requested colony charter is not permitted for this site.";
                return null;
            }
            if (order.Kind == OrderKind.NoOp) return order.Destination >= 0 || order.Target >= 0 || order.Population != 0 ? "Wait cannot include movement or another action." : null;
            if (order.Kind == OrderKind.Dispatch)
            {
                if (settlement == null || order.Destination >= 0 || order.Target >= 0 || order.Population <= 0)
                    return "Dispatch must use available gatherers and preserve the camp's minimum population.";
                int maxGatherers = o.WarfareEnabled || settlement.Captives > 0 ? settlement.FreeGatherers : settlement.Gatherers;
                int availablePop = o.WarfareEnabled || settlement.Captives > 0 ? settlement.FreePopulation : settlement.Population;
                return order.Population > maxGatherers || availablePop - order.Population < o.MinimumCamp
                    ? "Dispatch must use available gatherers and preserve the camp's minimum population." : null;
            }
            if (order.Kind == OrderKind.Reintegrate)
                return hunter == null || order.Destination >= 0 || order.Population != 0 || order.Target != source.Id || hunter.Tile != source.Tile ? "Hunters must be at their source camp to reintegrate." : null;
            if (order.Kind == OrderKind.Move || order.Destination >= 0)
            {
                if (!o.Tiles.TryGetValue(order.Destination, out var destTile)) return "Destination is outside current sight.";
                int budget = hunter == null ? o.CampMovement : o.HunterMovement;
                int dist = o.Map.Distance(tile, order.Destination);
                bool reachable;
                if (dist > budget || !EnterTile(o, destTile, hunter != null))
                    reachable = false;
                else if (dist == 0)
                    reachable = true;
                else if (dist == 1)
                    reachable = (hunter != null && destTile.Aquatic ? o.WaterMovementCost : 1) <= budget;
                else
                    reachable = o.Map.Reachable(tile, order.Destination, budget, n => Enter(o, n, hunter != null), n => hunter != null && o.Tiles[n].Aquatic ? o.WaterMovementCost : 1);
                if (!reachable) return "Destination is unreachable within this turn's movement allowance.";
                if (settlement != null && CampSpacingBlocked(o, settlement.Id, tile, order.Destination)) return "Destination is closer than the minimum camp spacing to another observed camp.";
            }
            if (order.Kind == OrderKind.Move) return order.Population != 0 || order.Target >= 0 ? "Movement cannot include a separate target or dispatch." : null;
            if (hunter == null) return "This order requires a hunter group.";
            if (order.Population != 0) return "This order cannot change the group population.";
            if (order.Kind == OrderKind.Hunt)
            {
                var herds = o.Herds;
                for (int i = 0; i < herds.Count; i++)
                {
                    var h = herds[i];
                    if (h.Id == order.Target && !h.Domestic) return null;
                }
                return "Hunt target is not a currently visible wild herd.";
            }
            if (order.Kind == OrderKind.Fish)
            {
                int final = order.Destination >= 0 ? order.Destination : tile;
                return !o.Tiles.TryGetValue(order.Target, out var target) || !target.Aquatic || o.Map.Distance(final, order.Target) > 1 ? "Fishing requires an accessible adjacent freshwater or shallow tile." : null;
            }
            if (order.Kind == OrderKind.Prospect)
            {
                if (!o.ExpeditionsEnabled) return "Prospecting requires expeditions to be enabled.";
                return order.Target < 0 ? null : "Prospecting cannot specify a target entity or tile.";
            }
            return "Unknown order.";
        }
        // A camp may always stay put. Any other destination must keep the minimum spacing from every camp
        // this observation can see (own camps and visible foreign camps); unseen camps are enforced only by resolution.
        public static bool CampSpacingBlocked(AgentObservation o, int camp, int origin, int destination)
        {
            if (destination == origin) return false;
            var settlements = o.Settlements;
            for (int i = 0; i < settlements.Count; i++)
            {
                var other = settlements[i];
                if (other.Id != camp && o.Map.Distance(destination, other.Tile) < o.MobileCampSpacing) return true;
            }
            var rivals = o.Rivals;
            for (int i = 0; i < rivals.Count; i++)
                if (o.Map.Distance(destination, rivals[i].Tile) < o.MobileCampSpacing) return true;
            return false;
        }
        private static bool EnterTile(AgentObservation o, TileObservation t, bool hunter)
            => t.ElevationLevel < 10 && (t.Land || (hunter && o.Watercraft && t.Terrain == Terrain.Shallows));
        private static bool Enter(AgentObservation o, int n, bool hunter) => o.Tiles.TryGetValue(n, out var t) && EnterTile(o, t, hunter);
    }
    [Serializable]
    public sealed class EntityActionMask
    {
        public int Entity, MinimumDispatch, MaximumDispatch;
        public EconomicConstraints Economy;
        public List<Order> Actions = new List<Order>();
        public bool Allows(Order order)
        {
            if (order == null || order.Entity != Entity) return false;
            if (order.Kind == OrderKind.Economy)
                return order.Target < 0 && order.Destination < 0 && order.Population == 0 && EconomicIntents.Validate(Economy, order.Economy) == null;
            if (order.Economy != null) return false;
            if (order.Kind == OrderKind.Dispatch)
                return order.Target < 0 && order.Destination < 0 && order.Population >= MinimumDispatch && order.Population <= MaximumDispatch && MinimumDispatch > 0;
            for (int i = 0; i < Actions.Count; i++)
            {
                var a = Actions[i];
                if (a != null && a.Economy == null && a.Kind == order.Kind && a.Entity == order.Entity
                    && a.Target == order.Target && a.Destination == order.Destination && a.Population == order.Population)
                    return true;
            }
            return false;
        }
    }
    public static class LegalActions
    {
        private static readonly FissionPolicy[] AllFissionPolicies = (FissionPolicy[])Enum.GetValues(typeof(FissionPolicy));
        private static readonly ImmigrationPolicy[] AllImmigrationPolicies = (ImmigrationPolicy[])Enum.GetValues(typeof(ImmigrationPolicy));
        private static readonly CivicFocus[] AllCivicFocuses = (CivicFocus[])Enum.GetValues(typeof(CivicFocus));
        private static readonly MartialFocus[] AllMartialFocuses = (MartialFocus[])Enum.GetValues(typeof(MartialFocus));
        private static readonly SecurityPosture[] AllSecurityPostures = (SecurityPosture[])Enum.GetValues(typeof(SecurityPosture));
        private static readonly TributeResponsePosture[] AllTributePostures = (TributeResponsePosture[])Enum.GetValues(typeof(TributeResponsePosture));

        public static EntityActionMask[] Build(AgentObservation o)
        {
            int sCount = o.Settlements.Count;
            int hCount = o.Hunters.Count;
            int total = sCount + hCount;
            if (total == 0)
            {
                o.CachedLegalActions = Array.Empty<EntityActionMask>();
                return Array.Empty<EntityActionMask>();
            }

            var entityIds = new int[total];
            var entityCamps = new SettlementObservation[total];
            var entityHunters = new UnitObservation[total];
            int idx = 0;
            for (int i = 0; i < sCount; i++)
            {
                var c = o.Settlements[i];
                entityIds[idx] = c.Id;
                entityCamps[idx] = c;
                idx++;
            }
            for (int i = 0; i < hCount; i++)
            {
                var h = o.Hunters[i];
                entityIds[idx] = h.Id;
                entityHunters[idx] = h;
                idx++;
            }
            if (total > 1)
            {
                // Small insertion sort (typically 1-4 entities) keeps camps/hunters paired with ascending IDs.
                for (int i = 1; i < total; i++)
                {
                    int keyId = entityIds[i];
                    var keyCamp = entityCamps[i];
                    var keyHunter = entityHunters[i];
                    int j = i - 1;
                    while (j >= 0 && entityIds[j] > keyId)
                    {
                        entityIds[j + 1] = entityIds[j];
                        entityCamps[j + 1] = entityCamps[j];
                        entityHunters[j + 1] = entityHunters[j];
                        j--;
                    }
                    entityIds[j + 1] = keyId;
                    entityCamps[j + 1] = keyCamp;
                    entityHunters[j + 1] = keyHunter;
                }
            }

            var result = new EntityActionMask[total];
            var destBuffer = new List<int>(24);
            for (int e = 0; e < total; e++)
            {
                int entity = entityIds[e];
                var camp = entityCamps[e];
                var hunter = entityHunters[e];
                var mask = new EntityActionMask { Entity = entity, Actions = new List<Order>(64) };
                var source = camp ?? OrderRules.FindSettlement(o, hunter.SourceCamp);
                if (source == null || source.LinkedPopulation == 0)
                {
                    result[e] = mask;
                    continue;
                }
                void Add(Order order) { if (OrderRules.Validate(o, order, camp, hunter) == null) mask.Actions.Add(order); }
                mask.Actions.Add(new Order(OrderKind.NoOp, entity));
                int origin = camp != null ? camp.Tile : hunter.Tile;
                destBuffer.Clear();
                foreach (int tile in o.Map.Radius(origin, camp == null ? o.HunterMovement : o.CampMovement))
                    destBuffer.Add(tile);
                destBuffer.Sort();
                for (int d = 0; d < destBuffer.Count; d++)
                    Add(new Order(OrderKind.Move, entity, destination: destBuffer[d]));
                if (camp != null)
                {
                    if (camp.Agriculture || camp.Husbandry || camp.FishingEnabled)
                    {
                        mask.Economy = EconomicIntents.Constraints(o, camp);
                        Add(new Order(OrderKind.Economy, entity) { Economy = camp.Economy.Copy() });
                    }
                    for (int i = 0; i < AllFissionPolicies.Length; i++)
                        mask.Actions.Add(new Order(OrderKind.FissionPolicy, entity, target: (int)AllFissionPolicies[i]));
                    if (o.CivicGovernanceEnabled)
                    {
                        for (int i = 0; i < AllImmigrationPolicies.Length; i++)
                            mask.Actions.Add(new Order(OrderKind.ImmigrationPolicy, entity, target: (int)AllImmigrationPolicies[i]));
                        for (int i = 0; i < AllCivicFocuses.Length; i++)
                            mask.Actions.Add(new Order(OrderKind.CivicFocus, entity, target: (int)AllCivicFocuses[i]));
                    }
                    if (o.WarfareEnabled)
                    {
                        for (int i = 0; i < AllMartialFocuses.Length; i++)
                            mask.Actions.Add(new Order(OrderKind.MartialFocus, entity, target: (int)AllMartialFocuses[i]));
                        for (int i = 0; i < AllSecurityPostures.Length; i++)
                            mask.Actions.Add(new Order(OrderKind.SecurityPosture, entity, target: (int)AllSecurityPostures[i]));
                        if (camp.FreePopulation >= o.MinimumCamp && camp.RaidTargetCamps != null)
                            for (int i = 0; i < camp.RaidTargetCamps.Length; i++)
                                mask.Actions.Add(new Order(OrderKind.LaunchRaid, entity, target: camp.RaidTargetCamps[i]));
                    }
                    if (o.PolitiesEnabled)
                    {
                        for (int i = 0; i < AllTributePostures.Length; i++)
                        {
                            int tp = (int)AllTributePostures[i];
                            mask.Actions.Add(new Order(OrderKind.TributePosture, entity, target: tp, destination: -1, population: 0));
                            mask.Actions.Add(new Order(OrderKind.TributePosture, entity, target: tp, destination: -1, population: 1));
                        }
                        bool canConf = camp.OverlordCamp < 0
                            && !(camp.ConfederacyId > 0 && camp.ConfederacyMembers != null && camp.ConfederacyMembers.Length >= o.MaxConfederacyMembers);
                        if (canConf && camp.PolityConfederacyTargets != null)
                        {
                            for (int i = 0; i < camp.PolityConfederacyTargets.Length; i++)
                            {
                                int targetCamp = camp.PolityConfederacyTargets[i];
                                mask.Actions.Add(new Order(OrderKind.ProposeConfederacy, entity, target: targetCamp, destination: -1, population: 0));
                                mask.Actions.Add(new Order(OrderKind.ProposeConfederacy, entity, target: targetCamp, destination: -1, population: 1));
                            }
                        }
                        int subCount = camp.Subordinates != null ? camp.Subordinates.Length : 0;
                        bool canOfferPatron = camp.OverlordCamp < 0 && subCount < o.MaxTributariesPerOverlord;
                        bool canRequestPatron = camp.OverlordCamp < 0 && subCount == 0 && camp.ConfederacyId == 0;
                        if ((canOfferPatron || canRequestPatron) && camp.PolityPatronageTargets != null)
                        {
                            for (int i = 0; i < camp.PolityPatronageTargets.Length; i++)
                            {
                                int targetCamp = camp.PolityPatronageTargets[i];
                                if (canOfferPatron)
                                {
                                    mask.Actions.Add(new Order(OrderKind.ProposePatronage, entity, target: targetCamp, destination: -1, population: 0));
                                    mask.Actions.Add(new Order(OrderKind.ProposePatronage, entity, target: targetCamp, destination: -1, population: 1));
                                }
                                if (canRequestPatron)
                                    mask.Actions.Add(new Order(OrderKind.ProposePatronage, entity, target: targetCamp, destination: -1, population: 2));
                            }
                        }
                        if (camp.CanProjectCoercion && camp.OverlordCamp < 0 && camp.PolityTributeTargets != null)
                        {
                            for (int i = 0; i < camp.PolityTributeTargets.Length; i++)
                            {
                                var tt = camp.PolityTributeTargets[i];
                                if (tt == null || tt.AllowedFormMask == 0) continue;
                                for (int form = 0; form < 5; form++)
                                {
                                    if ((tt.AllowedFormMask & (1 << form)) == 0) continue;
                                    int basePop = form * 3;
                                    mask.Actions.Add(new Order(OrderKind.DemandTribute, entity, target: tt.Camp, destination: -1, population: basePop));
                                    mask.Actions.Add(new Order(OrderKind.DemandTribute, entity, target: tt.Camp, destination: -1, population: basePop + 1));
                                    mask.Actions.Add(new Order(OrderKind.DemandTribute, entity, target: tt.Camp, destination: -1, population: basePop + 2));
                                }
                            }
                        }
                        if (camp.OverlordCamp >= 0)
                        {
                            mask.Actions.Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: camp.OverlordCamp, destination: -1, population: 0));
                            mask.Actions.Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: camp.OverlordCamp, destination: -1, population: 1));
                        }
                        if (camp.ConfederacyId > 0 && camp.ConfederacyAnchorCamp >= 0)
                        {
                            mask.Actions.Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: camp.ConfederacyAnchorCamp, destination: -1, population: 0));
                        }
                        if (camp.Subordinates != null)
                        {
                            for (int i = 0; i < camp.Subordinates.Length; i++)
                            {
                                var sub = camp.Subordinates[i];
                                if (sub == null) continue;
                                mask.Actions.Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: sub.Camp, destination: -1, population: 0));
                                mask.Actions.Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: sub.Camp, destination: -1, population: 1));
                                mask.Actions.Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: sub.Camp, destination: -1, population: 2));
                            }
                        }
                    }
                    if (o.GovernanceEnabled)
                    {
                        if (camp.GovernanceDirectiveTargets != null)
                        {
                            for (int i = 0; i < camp.GovernanceDirectiveTargets.Length; i++)
                            {
                                var dt = camp.GovernanceDirectiveTargets[i];
                                if (dt == null || dt.AllowedDirectiveMask == 0) continue;
                                for (int dir = 0; dir <= (int)SubordinateDirective.TributeFocus; dir++)
                                {
                                    if ((dt.AllowedDirectiveMask & (1 << dir)) == 0) continue;
                                    mask.Actions.Add(new Order(OrderKind.IssueDirective, entity, target: dt.Camp, destination: -1, population: dir));
                                }
                            }
                        }
                        if (camp.OverlordCamp < 0)
                        {
                            if (camp.CanDirectAnnexCivicGate && camp.GovernancePeacefulAnnexTargets != null)
                            {
                                for (int i = 0; i < camp.GovernancePeacefulAnnexTargets.Length; i++)
                                    mask.Actions.Add(new Order(OrderKind.AnnexOrSubjugate, entity, target: camp.GovernancePeacefulAnnexTargets[i], destination: -1, population: (int)ConquestMode.PeacefulAnnex));
                            }
                            if (camp.CanProjectCoercion && camp.GovernanceConquestTargets != null)
                            {
                                for (int i = 0; i < camp.GovernanceConquestTargets.Length; i++)
                                {
                                    var ct = camp.GovernanceConquestTargets[i];
                                    if (ct == null || ct.AllowedModeMask == 0) continue;
                                    for (int mode = 1; mode <= (int)ConquestMode.ConquerHarshSubjugate; mode++)
                                    {
                                        if ((ct.AllowedModeMask & (1 << mode)) == 0) continue;
                                        mask.Actions.Add(new Order(OrderKind.AnnexOrSubjugate, entity, target: ct.Camp, destination: -1, population: mode));
                                    }
                                }
                            }
                        }
                    }
                    if (o.ColonizationEnabled && camp.OverlordCamp < 0 && camp.ColonyTargets != null)
                    {
                        for (int i = 0; i < camp.ColonyTargets.Length; i++)
                        {
                            var ct = camp.ColonyTargets[i];
                            if (ct == null || ct.AllowedCharterMask == 0) continue;
                            for (int charter = 0; charter <= (int)ColonyCharter.IntegratedCore; charter++)
                            {
                                if ((ct.AllowedCharterMask & (1 << charter)) == 0) continue;
                                mask.Actions.Add(new Order(OrderKind.FoundColony, entity, target: ct.Tile, destination: -1, population: charter));
                            }
                        }
                    }
                    int maxGatherers = o.WarfareEnabled || camp.Captives > 0 ? camp.FreeGatherers : camp.Gatherers;
                    int availablePop = o.WarfareEnabled || camp.Captives > 0 ? camp.FreePopulation : camp.Population;
                    int max = Math.Min(maxGatherers, availablePop - o.MinimumCamp);
                    if (max > 0)
                    {
                        mask.MinimumDispatch = 1;
                        mask.MaximumDispatch = max;
                    }
                }
                else
                {
                    Add(new Order(OrderKind.Reintegrate, entity, hunter.SourceCamp));
                    var herds = o.Herds;
                    for (int di = -1; di < destBuffer.Count; di++)
                    {
                        int destination = di < 0 ? -1 : destBuffer[di];
                        for (int hi = 0; hi < herds.Count; hi++)
                            if (!herds[hi].Domestic) Add(new Order(OrderKind.Hunt, entity, herds[hi].Id, destination));
                        foreach (int fish in o.Map.Radius(destination < 0 ? origin : destination, 1))
                            Add(new Order(OrderKind.Fish, entity, fish, destination));
                        if (o.ExpeditionsEnabled) Add(new Order(OrderKind.Prospect, entity, destination: destination));
                    }
                }
                int actCount = mask.Actions.Count;
                if (actCount > 1)
                {
                    var keys = new string[actCount];
                    var sorted = new Order[actCount];
                    for (int i = 0; i < actCount; i++)
                    {
                        var act = mask.Actions[i];
                        sorted[i] = act;
                        keys[i] = act.ToString();
                    }
                    Array.Sort(keys, sorted, StringComparer.Ordinal);
                    mask.Actions.Clear();
                    for (int i = 0; i < actCount; i++) mask.Actions.Add(sorted[i]);
                }
                result[e] = mask;
            }
            o.CachedLegalActions = result;
            return result;
        }
    }
}
