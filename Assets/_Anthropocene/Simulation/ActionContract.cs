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
            var settlement = o.Settlements.FirstOrDefault(c => c.Id == order.Entity);
            var hunter = o.Hunters.FirstOrDefault(h => h.Id == order.Entity);
            if (settlement == null && hunter == null) return "Entity is not controlled by this tribe.";
            var source = settlement ?? o.Settlements.FirstOrDefault(c => c.Id == hunter.SourceCamp);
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
                if (!o.Tiles.ContainsKey(order.Destination)) return "Destination is outside current sight.";
                int budget = hunter == null ? o.CampMovement : o.HunterMovement;
                if (!o.Map.Reachable(tile, order.Destination, budget, n => Enter(o, n, hunter != null), n => hunter != null && o.Tiles[n].Aquatic ? o.WaterMovementCost : 1)) return "Destination is unreachable within this turn's movement allowance.";
                if (settlement != null && CampSpacingBlocked(o, settlement.Id, tile, order.Destination)) return "Destination is closer than the minimum camp spacing to another observed camp.";
            }
            if (order.Kind == OrderKind.Move) return order.Population != 0 || order.Target >= 0 ? "Movement cannot include a separate target or dispatch." : null;
            if (hunter == null) return "This order requires a hunter group.";
            if (order.Population != 0) return "This order cannot change the group population.";
            if (order.Kind == OrderKind.Hunt) return o.Herds.Any(h => h.Id == order.Target && !h.Domestic) ? null : "Hunt target is not a currently visible wild herd.";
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
            foreach (var other in o.Settlements) if (other.Id != camp && o.Map.Distance(destination, other.Tile) < o.MobileCampSpacing) return true;
            foreach (var rival in o.Rivals) if (o.Map.Distance(destination, rival.Tile) < o.MobileCampSpacing) return true;
            return false;
        }
        private static bool Enter(AgentObservation o, int n, bool hunter) => o.Tiles.TryGetValue(n, out var t) && t.ElevationLevel < 10 && (t.Land || hunter && o.Watercraft && t.Terrain == Terrain.Shallows);
    }
    [Serializable]
    public sealed class EntityActionMask
    {
        public int Entity, MinimumDispatch, MaximumDispatch;
        public EconomicConstraints Economy;
        public List<Order> Actions = new List<Order>();
        public bool Allows(Order order) => order != null && order.Entity == Entity && (order.Kind == OrderKind.Economy ? order.Target < 0 && order.Destination < 0 && order.Population == 0 && EconomicIntents.Validate(Economy, order.Economy) == null : order.Economy == null && (order.Kind == OrderKind.Dispatch ? order.Target < 0 && order.Destination < 0 && order.Population >= MinimumDispatch && order.Population <= MaximumDispatch && MinimumDispatch > 0 : Actions.Any(a => a.ToString() == order.ToString())));
    }
    public static class LegalActions
    {
        public static EntityActionMask[] Build(AgentObservation o)
        {
            var result = new List<EntityActionMask>();
            foreach (int entity in o.Settlements.Select(c => c.Id).Concat(o.Hunters.Select(h => h.Id)).OrderBy(n => n))
            {
                var mask = new EntityActionMask { Entity = entity };
                void Add(Order order) { if (OrderRules.Validate(o, order) == null) mask.Actions.Add(order); }
                Add(new Order(OrderKind.NoOp, entity));
                var camp = o.Settlements.FirstOrDefault(c => c.Id == entity); var hunter = o.Hunters.FirstOrDefault(h => h.Id == entity);
                int origin = camp != null ? camp.Tile : hunter.Tile;
                var destinations = o.Map.Radius(origin, camp == null ? o.HunterMovement : o.CampMovement).OrderBy(n => n).ToArray();
                foreach (int n in destinations) Add(new Order(OrderKind.Move, entity, destination: n));
                if (camp != null)
                {
                    if (camp.Agriculture || camp.Husbandry || camp.FishingEnabled) { mask.Economy = EconomicIntents.Constraints(o, camp); Add(new Order(OrderKind.Economy, entity) { Economy = camp.Economy.Copy() }); }
                    foreach (FissionPolicy policy in Enum.GetValues(typeof(FissionPolicy))) Add(new Order(OrderKind.FissionPolicy, entity, target: (int)policy));
                    if (o.CivicGovernanceEnabled)
                    {
                        foreach (ImmigrationPolicy policy in Enum.GetValues(typeof(ImmigrationPolicy))) Add(new Order(OrderKind.ImmigrationPolicy, entity, target: (int)policy));
                        foreach (CivicFocus focus in Enum.GetValues(typeof(CivicFocus))) Add(new Order(OrderKind.CivicFocus, entity, target: (int)focus));
                    }
                    if (o.WarfareEnabled)
                    {
                        foreach (MartialFocus focus in Enum.GetValues(typeof(MartialFocus))) Add(new Order(OrderKind.MartialFocus, entity, target: (int)focus));
                        foreach (SecurityPosture posture in Enum.GetValues(typeof(SecurityPosture))) Add(new Order(OrderKind.SecurityPosture, entity, target: (int)posture));
                        if (camp.RaidTargetCamps != null)
                            foreach (int targetCamp in camp.RaidTargetCamps)
                                Add(new Order(OrderKind.LaunchRaid, entity, target: targetCamp));
                    }
                    if (o.PolitiesEnabled)
                    {
                        foreach (TributeResponsePosture posture in Enum.GetValues(typeof(TributeResponsePosture)))
                        {
                            Add(new Order(OrderKind.TributePosture, entity, target: (int)posture, destination: -1, population: 0));
                            Add(new Order(OrderKind.TributePosture, entity, target: (int)posture, destination: -1, population: 1));
                        }
                        if (camp.PolityConfederacyTargets != null)
                        {
                            for (int i = 0; i < camp.PolityConfederacyTargets.Length; i++)
                            {
                                int targetCamp = camp.PolityConfederacyTargets[i];
                                Add(new Order(OrderKind.ProposeConfederacy, entity, target: targetCamp, destination: -1, population: 0));
                                Add(new Order(OrderKind.ProposeConfederacy, entity, target: targetCamp, destination: -1, population: 1));
                            }
                        }
                        if (camp.PolityPatronageTargets != null)
                        {
                            for (int i = 0; i < camp.PolityPatronageTargets.Length; i++)
                            {
                                int targetCamp = camp.PolityPatronageTargets[i];
                                Add(new Order(OrderKind.ProposePatronage, entity, target: targetCamp, destination: -1, population: 0));
                                Add(new Order(OrderKind.ProposePatronage, entity, target: targetCamp, destination: -1, population: 1));
                                Add(new Order(OrderKind.ProposePatronage, entity, target: targetCamp, destination: -1, population: 2));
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
                                    for (int tier = 0; tier < 3; tier++)
                                        Add(new Order(OrderKind.DemandTribute, entity, target: tt.Camp, destination: -1, population: form * 3 + tier));
                                }
                            }
                        }
                        if (camp.OverlordCamp >= 0)
                        {
                            Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: camp.OverlordCamp, destination: -1, population: 0));
                            Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: camp.OverlordCamp, destination: -1, population: 1));
                        }
                        if (camp.ConfederacyId > 0 && camp.ConfederacyAnchorCamp >= 0)
                        {
                            Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: camp.ConfederacyAnchorCamp, destination: -1, population: 0));
                        }
                        if (camp.Subordinates != null)
                        {
                            for (int i = 0; i < camp.Subordinates.Length; i++)
                            {
                                var sub = camp.Subordinates[i];
                                if (sub == null) continue;
                                Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: sub.Camp, destination: -1, population: 0));
                                Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: sub.Camp, destination: -1, population: 1));
                                Add(new Order(OrderKind.RenegotiateOrSecede, entity, target: sub.Camp, destination: -1, population: 2));
                            }
                        }
                    }
                    int maxGatherers = o.WarfareEnabled || camp.Captives > 0 ? camp.FreeGatherers : camp.Gatherers;
                    int availablePop = o.WarfareEnabled || camp.Captives > 0 ? camp.FreePopulation : camp.Population;
                    int max = Math.Min(maxGatherers, availablePop - o.MinimumCamp);
                    if (OrderRules.Validate(o, new Order(OrderKind.Dispatch, entity, population: max)) == null) { mask.MinimumDispatch = 1; mask.MaximumDispatch = max; }
                }
                else
                {
                    Add(new Order(OrderKind.Reintegrate, entity, hunter.SourceCamp));
                    foreach (int destination in new[] { -1 }.Concat(destinations))
                    {
                        foreach (var herd in o.Herds.Where(h => !h.Domestic)) Add(new Order(OrderKind.Hunt, entity, herd.Id, destination));
                        foreach (int fish in o.Map.Radius(destination < 0 ? origin : destination, 1)) Add(new Order(OrderKind.Fish, entity, fish, destination));
                        if (o.ExpeditionsEnabled) Add(new Order(OrderKind.Prospect, entity, destination: destination));
                    }
                }
                mask.Actions = mask.Actions.OrderBy(a => a.ToString(), StringComparer.Ordinal).ToList(); result.Add(mask);
            }
            return result.ToArray();
        }
    }
}
