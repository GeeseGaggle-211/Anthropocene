using System;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class FoodPreservationSettings
    {
        public double StorageMultiplier = 2, DistancePenaltyReduction = .5, PotsPerResident = .1;
        public double PracticePerYear = 1;
        public void Validate()
        {
            var values = new[] { StorageMultiplier, DistancePenaltyReduction, PotsPerResident, PracticePerYear };
            if (values.Any(v => double.IsNaN(v) || double.IsInfinity(v) || v < 0) ||
                StorageMultiplier < 1 || DistancePenaltyReduction > 1 || PotsPerResident <= 0 || PracticePerYear <= 0)
                throw new ArgumentException("Invalid food preservation settings.");
        }
    }

    // Discovery uses completed food handling, not speculative production or a new
    // food source. Knowledge commits at Close; prepared plans keep opening terms.
    public static class FoodPreservation
    {
        public static bool Learned(WorldState w, Camp c)
            => w.Config.Preservation != null && c != null && c.People.HasTech(NeolithicTech.FoodPreservation);
        public static double StorageMultiplier(WorldState w, Camp c)
            => Learned(w, c) ? w.Config.Preservation.StorageMultiplier : 1;
        public static double FoodPerPot(WorldState w, Camp c)
            => w.Config.Neolithic.PotStorageFoodPerUnit * StorageMultiplier(w, c);
        public static double PotteryCoverage(WorldState w, Camp c)
            => w.Config.Preservation == null || c == null || c.Population <= 0 ? 0 :
                Numbers.Clamp(Math.Max(0, c.Inventory.Pots) / (c.Population * w.Config.Preservation.PotsPerResident), 0, 1);
        public static double DistanceRetention(WorldState w, Camp c, double ordinaryRetention)
            => !Learned(w, c) || !c.IsVillage ? ordinaryRetention : ordinaryRetention +
                (1 - ordinaryRetention) * w.Config.Preservation.DistancePenaltyReduction * PotteryCoverage(w, c);

        internal static void Close(WorldState w, TurnRecord record)
        {
            if (w.Config.Preservation == null) return;
            var camps = w.Camps.ToDictionary(c => c.Id);
            foreach (var report in record.Demographics.OrderBy(d => d.Camp))
            {
                if (!camps.TryGetValue(report.Camp, out var c) || !c.IsVillage || c.Population <= 0 ||
                    !c.People.HasTech(NeolithicTech.Pottery) || Learned(w, c) || report.Years <= 0 ||
                    report.FoodRequired <= 0 || report.FoodReceived <= 0) continue;
                double reserve = NeolithicProduction.DesiredReserveFood(w, report.StartingPopulation);
                double pressure = Math.Max(Numbers.Clamp(1 - report.FoodConsumed / report.FoodRequired, 0, 1),
                    reserve > 0 ? Numbers.Clamp(1 - report.FinalReserves / reserve, 0, 1) : 0);
                // Exclude manufacturing and growth already paid. Opening stock is
                // not harvest surplus, and waste is not added a second time.
                double surplus = Numbers.Clamp((report.FoodReceived + report.TradeFood - report.FoodConsumed -
                    report.ManufacturingFood - report.GrowthFoodAccepted) / report.FoodRequired, 0, 1);
                double handling = Numbers.Clamp(report.FoodReceived / report.FoodRequired, 0, 1);
                double work = report.Years * w.Config.Preservation.PracticePerYear * PotteryCoverage(w, c) *
                    handling * Math.Max(pressure, surplus);
                if (!(work > 0)) continue;
                c.People.CraftExperience.TryGetValue(NeolithicTech.FoodPreservation, out double prior);
                double progress = prior + work;
                c.People.CraftExperience[NeolithicTech.FoodPreservation] = progress;
                if (progress < w.Config.Neolithic.CraftMasteryThreshold) continue;
                c.People.NeolithicTechnologies.Add(NeolithicTech.FoodPreservation);
                record.Log("Society " + c.SocietyId + " attained FoodPreservation through pottery-supported food handling.");
            }
        }
    }
}
