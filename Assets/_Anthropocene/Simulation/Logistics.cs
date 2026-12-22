using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    public static class Supply
    {
        public static bool InRange(WorldState w, Camp camp, int tile) => w.Map.Reachable(camp.Tile, tile, w.Config.SupplyRange, n => w.CanEnter(n, true, camp));
        public static bool Connected(WorldState w, Hunter h) => InRange(w, w.Camps.First(c => c.Id == h.SourceCamp), h.Tile);
        private static double BaseCapacity(WorldState w, Hunter h)
            => h.Population * Math.Max(w.Config.CarryingCapacityPerHunter,
                w.Config.Consumption * w.Config.GenerationIntervals * w.Config.HunterCarryGenerations);
        internal static double MaxCapacity(WorldState w, Hunter h)
            => MaxCapacityFor(w, w.Config.Expeditions == null ? null : w.Camps.FirstOrDefault(c => c.Id == h.SourceCamp), h);
        private static double MaxCapacityFor(WorldState w, Camp camp, Hunter h)
        {
            double baseCapacity = BaseCapacity(w, h);
            if (w.Config.Expeditions == null) return baseCapacity;
            return camp?.People != null && camp.People.HasTech(NeolithicTech.Pottery)
                ? baseCapacity * (1.0 + w.Config.Expeditions.PotteryCarryBonus)
                : baseCapacity;
        }
        public static double Capacity(WorldState w, Hunter h)
            => CapacityFor(w, w.Config.Expeditions == null ? null : w.Camps.FirstOrDefault(c => c.Id == h.SourceCamp), h);
        private static double CapacityFor(WorldState w, Camp camp, Hunter h)
        {
            double baseCapacity = BaseCapacity(w, h);
            if (w.Config.Expeditions == null) return baseCapacity;
            return baseCapacity * ExpeditionEconomy.EnduranceMultiplier(w, camp);
        }
        // A shrinking calendar changes the next provisioning target, not the
        // legality of stock carried from the just-committed physical interval.
        internal static double CommittedCapacity(WorldState w, Hunter h)
        {
            double days = w.Config.TurnDays;
            if (w.Config.SmoothCalendar != null && w.History.Count > 0)
            {
                var last = w.History[w.History.Count - 1];
                if (Math.Abs(last.StartDays + last.Duration - w.Days) < 1e-7) days = Math.Max(days, last.Duration);
            }
            double baseCommitted = h.Population * Math.Max(w.Config.CarryingCapacityPerHunter,
                w.Config.Consumption * days / w.Config.BaseDays * w.Config.HunterCarryGenerations);
            if (w.Config.Expeditions == null) return baseCommitted;
            var camp = w.Camps.FirstOrDefault(c => c.Id == h.SourceCamp);
            // Jars loaded at departure remain in the detached party's hands even if home-camp Pots decay or are traded.
            return camp?.People != null && camp.People.HasTech(NeolithicTech.Pottery)
                ? baseCommitted * (1.0 + w.Config.Expeditions.PotteryCarryBonus)
                : baseCommitted;
        }

        private static LogisticsRecord Entry(TurnRecord record, Hunter h)
        {
            var entry = record.Logistics.FirstOrDefault(e => e.Hunter == h.Id);
            if (entry == null) { entry = new LogisticsRecord { Hunter = h.Id, Camp = h.SourceCamp }; record.Logistics.Add(entry); }
            return entry;
        }
        private static Dictionary<int, Camp> BuildCampIndex(WorldState w)
        {
            var map = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) map[w.Camps[i].Id] = w.Camps[i];
            return map;
        }
        private static Dictionary<int, LogisticsRecord> BuildLogisticsIndex(TurnRecord record)
        {
            var map = new Dictionary<int, LogisticsRecord>(record.Logistics.Count);
            for (int i = 0; i < record.Logistics.Count; i++)
            {
                var e = record.Logistics[i];
                if (e != null && !map.ContainsKey(e.Hunter)) map[e.Hunter] = e;
            }
            return map;
        }
        private static LogisticsRecord EntryIndexed(TurnRecord record, Dictionary<int, LogisticsRecord> byHunter, Hunter h)
        {
            if (!byHunter.TryGetValue(h.Id, out var entry))
            {
                entry = new LogisticsRecord { Hunter = h.Id, Camp = h.SourceCamp };
                record.Logistics.Add(entry);
                byHunter[h.Id] = entry;
            }
            return entry;
        }
        public static void ProvisionDepartures(WorldState w, List<Order> orders, TurnRecord record)
            => ProvisionDepartures(w, orders, record, null);
        internal static void ProvisionDepartures(WorldState w, List<Order> orders, TurnRecord record, CampPlacement placement)
        {
            if (w.Hunters.Count == 0) return;
            var campsById = BuildCampIndex(w);
            var movingEntities = new HashSet<int>();
            if (orders != null)
            {
                for (int i = 0; i < orders.Count; i++)
                {
                    var o = orders[i];
                    if (o != null && o.Destination >= 0) movingEntities.Add(o.Entity);
                }
            }
            var byHunter = BuildLogisticsIndex(record);
            foreach (var hunter in w.Hunters.OrderBy(h => h.Id))
            {
                var camp = campsById[hunter.SourceCamp];
                bool moving = movingEntities.Contains(hunter.Id) ||
                    (placement == null ? movingEntities.Contains(camp.Id) :
                        placement.Destinations[camp.Id] != camp.Tile);
                if (!moving || !InRange(w, camp, hunter.Tile)) continue;
                // Withdraw while the old planning-position supply path still exists, before movement commits.
                double baseDesired = hunter.Population * w.Config.Consumption * w.Config.GenerationIntervals * w.Config.ExpeditionProvisionTurns;
                double cap = CapacityFor(w, camp, hunter);
                double desired = w.Config.Expeditions == null
                    ? Math.Min(cap, baseDesired)
                    : Math.Min(cap, baseDesired * ExpeditionEconomy.EnduranceMultiplier(w, camp));
                double reserve = camp.Population * w.Config.Consumption * w.Config.GenerationIntervals * w.Config.CampProvisionReserveTurns;
                double loaded = Math.Min(Math.Max(0, desired - hunter.CarriedFood), Math.Max(0, camp.Food - reserve));
                camp.Food -= loaded; hunter.CarriedFood += loaded; EntryIndexed(record, byHunter, hunter).ProvisionsLoaded += loaded;
            }
        }
        public static void DepositReturns(WorldState w, TurnRecord record)
        {
            if (w.Hunters.Count == 0) return;
            var campsById = BuildCampIndex(w);
            var byHunter = BuildLogisticsIndex(record);
            foreach (var hunter in w.Hunters.OrderBy(h => h.Id))
            {
                var camp = campsById[hunter.SourceCamp];
                var entry = EntryIndexed(record, byHunter, hunter); entry.InSupply = InRange(w, camp, hunter.Tile);
                if (!entry.InSupply || hunter.CarriedFood <= 0) continue;
                entry.Deposited += hunter.CarriedFood; camp.Food += hunter.CarriedFood; hunter.CarriedFood = 0;
            }
        }
        public static void Award(WorldState w, Hunter hunter, double food, TurnRecord record, string kind = null)
        {
            var camp = w.Camps.First(c => c.Id == hunter.SourceCamp);
            var entry = Entry(record, hunter); entry.InSupply = InRange(w, camp, hunter.Tile);
            if (entry.InSupply)
            {
                if (kind == "Hunting") camp.AnimalFood += food;
                else if (kind == "Fishing") camp.AquaticFood += food;
                else camp.PlantFood += food;
                camp.StepFoodIncome += food;
            }
            else
            {
                double retained = Math.Min(food, Math.Max(0, CapacityFor(w, camp, hunter) - hunter.CarriedFood));
                hunter.CarriedFood += retained; entry.RetainedHarvest += retained; entry.Overflow += food - retained; entry.HarvestOverflow += food - retained;
            }
        }
        public static void Finish(WorldState w, TurnRecord record)
        {
            if (w.Hunters.Count == 0) return;
            var campsById = BuildCampIndex(w);
            var byHunter = BuildLogisticsIndex(record);
            foreach (var hunter in w.Hunters.OrderBy(h => h.Id))
            {
                var camp = campsById[hunter.SourceCamp];
                var entry = EntryIndexed(record, byHunter, hunter); entry.InSupply = InRange(w, camp, hunter.Tile);
                double limit = w.Config.Expeditions == null
                    ? CapacityFor(w, camp, hunter)
                    : MaxCapacityFor(w, camp, hunter);
                if (hunter.CarriedFood > limit) { entry.InventoryLoss += hunter.CarriedFood - limit; entry.Overflow += hunter.CarriedFood - limit; hunter.CarriedFood = limit; }
                entry.EndingCarriedFood = hunter.CarriedFood;
            }
        }
    }
}
