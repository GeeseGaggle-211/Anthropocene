using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Anthropocene.Simulation
{
    public sealed class HoverTiming
    {
        public int Candidate = -1, Displayed = -1;
        public double Alpha;
        private double since, lastTime, anchorX, anchorY;
        private string context;
        public void Observe(int tile, double x, double y, double now, string viewContext, double delay, double fadeIn, double fadeOut, double motion)
        {
            double dt = Math.Max(0, now - lastTime); lastTime = now;
            bool reset = tile != Candidate || viewContext != context || (x - anchorX) * (x - anchorX) + (y - anchorY) * (y - anchorY) > motion * motion;
            if (reset) { Candidate = tile; since = now; anchorX = x; anchorY = y; context = viewContext; }
            bool ready = Candidate >= 0 && now - since > delay;
            if (ready && (Displayed == Candidate || Alpha == 0)) { Displayed = Candidate; Alpha = Math.Min(1, Alpha + dt / fadeIn); }
            else Alpha = Math.Max(0, Alpha - dt / fadeOut);
            if (Alpha == 0 && !ready) Displayed = -1;
        }
    }
    public sealed class VisibleOccupant
    {
        public readonly int Id, SelectableId, Rank;
        public readonly string Key, Description, Badge;
        public VisibleOccupant(int id, int selectable, int rank, string key, string description, string badge = "") { Id = id; SelectableId = selectable; Rank = rank; Key = key; Description = description; Badge = badge; }
    }
    public static class TileDetails
    {
        public static VisibleOccupant[] Occupants(AgentObservation o, int tile)
        {
            if (!o.Tiles.ContainsKey(tile)) return new VisibleOccupant[0];
            var occupants = new List<VisibleOccupant>();
            foreach (var c in o.Settlements.Where(c => c.Tile == tile)) occupants.Add(new VisibleOccupant(c.Id, c.Id, 0, c.IsVillage ? "settlement.village" : "entity.camp", (c.IsVillage ? "Your village: " : "Your camp: ") + c.Population + " people"));
            foreach (var c in o.Rivals.Where(c => c.Tile == tile)) occupants.Add(new VisibleOccupant(c.Id, -1, 0, "entity.rivalcamp", "Tribe " + (c.Player + 1) + " camp; population unknown"));
            foreach (var h in o.Hunters.Where(h => h.Tile == tile))
            {
                string scoutNote = o.ExpeditionsEnabled && h.ScoutObjective != ScoutObjective.None
                    ? "; scouting " + h.ScoutObjective + (h.ScoutHomeReturn ? " (returning)" : h.ScoutTargetTile >= 0 ? " toward tile " + h.ScoutTargetTile : "")
                    : "";
                occupants.Add(new VisibleOccupant(h.Id, h.Id, 1, "entity.hunter", "Hunters " + h.Id + ": " + h.Population + " people; " + (h.InSupply ? "supplied by camp" : "beyond supply; provisions " + Knowledge.Bands[h.Provisions]) + scoutNote));
            }
            foreach (var h in o.ForeignHunters.Where(h => h.Tile == tile)) occupants.Add(new VisibleOccupant(h.Id, -1, 1, "entity.rivalhunter", "Tribe " + (h.Player + 1) + " hunters; population/provisions unknown"));
            foreach (var h in o.Herds.Where(h => h.Tile == tile))
            {
                string tracking = !h.Domestic && o.LikelyHerdDestinations.TryGetValue(h.Id, out int likely) ? "; trackers expect tile " + likely : "";
                occupants.Add(new VisibleOccupant(h.Id, -1, h.Domestic ? 3 : 2, h.Domestic ? "entity.domestic" : "species." + h.Species, (h.Domestic ? "Domestic " + h.Name.Replace("Wild ", "") : h.Name) + ": " + h.Count.Label + " animals" + (h.Domestic ? h.Owner == o.Player ? "; your livestock" : "; owner tribe " + (h.Owner + 1) : "") + tracking, h.Count.Compact));
            }
            return occupants.OrderBy(p => p.Rank).ThenBy(p => p.Id).ToArray();
        }
        // Remembered tiles are a distinct category: explored, outside current vision. They have
        // no occupants; only static geography and known-settlement snapshots are ever shown.
        public static bool IsRemembered(AgentObservation o, int tile) => !o.Tiles.ContainsKey(tile) && o.RememberedTiles.ContainsKey(tile);
        public static string[] KnownSettlementsAt(AgentObservation o, int tile)
        {
            if (!IsRemembered(o, tile)) return new string[0];
            return o.KnownSettlements.Where(c => !c.Moved && c.Tile == tile).OrderBy(c => c.Camp)
                .Select(c => "Tribe " + (c.Owner + 1) + " camp, last known turn " + c.Turn + " (" + c.Source + "); current state unknown").ToArray();
        }
        private static string BandLabel(int band)
            => Knowledge.Bands[Math.Max(0, Math.Min(Knowledge.Bands.Length - 1, band))];
        private static string SurveyAgeLabel(AgentObservation o, double surveyedDays)
        {
            double daysPerYear = o.DaysPerYear > 0 ? o.DaysPerYear : 365.0;
            double ageYears = Math.Max(0, (o.Days - surveyedDays) / daysPerYear);
            return "surveyed " + ageYears.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " yr ago";
        }
        private static void AppendExpeditionTileKnowledge(StringBuilder b, AgentObservation o, int id)
        {
            if (!o.ExpeditionsEnabled) return;
            if (o.DiscoveredDistantSources != null && o.DiscoveredDistantSources.Length > 0)
            {
                // Summarize per MaterialId deterministically (freshest survey, highest band, canonical Source tie-break)
                // using only dated ObservedBand and SurveyedDays — never live unseen stock or DeepQuantity.
                var bestByMaterial = new Dictionary<MaterialId, DiscoveredMaterialObservation>();
                for (int i = 0; i < o.DiscoveredDistantSources.Length; i++)
                {
                    var m = o.DiscoveredDistantSources[i];
                    if (m == null || m.Tile != id || m.Material == MaterialId.None) continue;
                    if (!bestByMaterial.TryGetValue(m.Material, out var existing)
                        || m.SurveyedDays > existing.SurveyedDays
                        || (m.SurveyedDays == existing.SurveyedDays && m.ObservedBand > existing.ObservedBand)
                        || (m.SurveyedDays == existing.SurveyedDays && m.ObservedBand == existing.ObservedBand
                            && string.Compare(m.Source, existing.Source, StringComparison.Ordinal) < 0))
                    {
                        bestByMaterial[m.Material] = m;
                    }
                }
                if (bestByMaterial.Count > 0)
                {
                    var parts = bestByMaterial.Values
                        .OrderBy(m => (int)m.Material)
                        .Select(m => m.DiscoveredDays <= 0 && m.SurveyedDays <= 0 && m.ObservedBand == 0
                            ? m.Material + " (known, unsurveyed)"
                            : m.Material + " (" + BandLabel(m.ObservedBand) + ", " + SurveyAgeLabel(o, m.SurveyedDays) + ")");
                    b.AppendLine("DISCOVERED MATERIALS · " + string.Join(" · ", parts));
                }
            }
            if (o.SurveyedTiles != null && o.SurveyedTiles.Length > 0)
            {
                TileSurveySnapshot snap = null;
                for (int i = 0; i < o.SurveyedTiles.Length; i++)
                {
                    var s = o.SurveyedTiles[i];
                    if (s != null && s.Tile == id) { snap = s; break; }
                }
                if (snap != null)
                {
                    string waterPart = snap.FreshwaterSource == FreshwaterSource.None
                        ? "water none"
                        : "water " + snap.FreshwaterSource + " (" + BandLabel(snap.FreshwaterBand) + ")";
                    string foragePart = "pasture " + BandLabel(snap.PastureForageBand);
                    string sitePart = "site support " + BandLabel(snap.SiteSupportBand);
                    string wildlifePart = !string.IsNullOrEmpty(snap.WildHerdSpecies) && snap.WildHerdBand > 0
                        ? " · wildlife " + snap.WildHerdSpecies + " (" + BandLabel(snap.WildHerdBand) + ")"
                        : "";
                    string claimPart = snap.HasObservedClaim ? " · observed claim" : "";
                    b.AppendLine("SURVEY · " + SurveyAgeLabel(o, snap.SurveyedDays) + " · "
                        + waterPart + " · " + foragePart + " · " + sitePart + wildlifePart + claimPart);
                }
            }
        }
        private static void AppendOwnSettlementExpedition(StringBuilder b, AgentObservation o, int id)
        {
            if (!o.ExpeditionsEnabled) return;
            foreach (var own in o.Settlements.Where(s => s.Tile == id).OrderBy(s => s.Id))
            {
                var pol = own.ExpeditionPolicy;
                string modeLabel = pol == null ? "Off"
                    : pol.Mode == ExpeditionMode.Target
                        ? "Target " + pol.TargetMaterial + " @ tile " + pol.TargetTile
                        : pol.Mode.ToString();
                string scoutLabel = pol != null && pol.AllowScouting ? "scouting on" : "scouting off";
                int siteCount = own.ExpeditionSites?.Length ?? 0;
                int needCount = own.InformationNeeds?.Length ?? 0;
                var lastExp = own.ExpeditionReports != null && own.ExpeditionReports.Length > 0
                    ? own.ExpeditionReports[0] : null;
                string reportPart = lastExp == null ? ""
                    : " · last " + lastExp.Status + " " + lastExp.Material + " @ tile " + lastExp.Tile
                      + " (crew " + lastExp.Crew + ", delivered "
                      + lastExp.Delivered.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + ")";
                b.AppendLine("EXPEDITION · " + modeLabel + " · max crew " + (pol?.MaxCrewPercent ?? 0) + "% · "
                    + scoutLabel + " · sites " + siteCount + " · needs " + needCount + reportPart);
            }
        }
        public static string DescribeRemembered(AgentObservation o, int id)
        {
            if (!IsRemembered(o, id)) return "";
            var t = o.RememberedTiles[id]; var b = new StringBuilder();
            b.AppendLine("REMEMBERED · " + (t.Land ? "LAND" : "WATER TILE") + " · (" + id % o.Map.Width + ", " + id / o.Map.Width + ") / tile " + id + " · " + t.Environment);
            b.AppendLine("Explored earlier; vegetation, food, herds and occupants are unknown until seen again.");
            b.AppendLine("Elevation " + t.ElevationLevel + "/10 · " + ElevationLevelStage.Description(t.ElevationLevel) + " · " + t.Relief);
            b.AppendLine("WATER · " + (t.WaterBody == WaterKind.Saltwater ? "Saltwater" : t.WaterBody == WaterKind.Freshwater ? "Freshwater body" : "No standing water"));
            foreach (var river in t.Rivers) b.AppendLine("River edge " + river.Side + ": flow " + new[] { "", "small", "medium", "large" }[river.FlowBand] + ", width " + river.Width.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            foreach (string settlement in KnownSettlementsAt(o, id)) b.AppendLine("KNOWN SETTLEMENT · " + settlement);
            AppendExpeditionTileKnowledge(b, o, id);
            return b.ToString().TrimEnd();
        }
        public static string Describe(AgentObservation o, int id, IEnumerable<Order> queued)
        {
            if (!o.Tiles.TryGetValue(id, out var t)) return DescribeRemembered(o, id);
            var b = new StringBuilder();
            b.AppendLine((t.Land ? "LAND" : "WATER TILE") + " · (" + id % o.Map.Width + ", " + id / o.Map.Width + ") / tile " + id + " · " + t.Environment);
            if (t.Land) b.AppendLine(t.NaturalVegetationRetention <= 0
                ? "VEGETATION · no standing natural vegetation; 0% of ecological " + t.CurrentVegetation + " service remains"
                : "VEGETATION · " + Vegetation.Label(t.Environment, t.EffectiveVegetation, t.River) + " · " + t.EffectiveVegetation + " standing cover; " + Math.Round(t.NaturalVegetationRetention * 100) + "% of ecological " + t.CurrentVegetation + " service remains");
            else b.AppendLine("PLANKTON / ALGAE · " + t.CurrentVegetation + " abundance / " + t.NaturalVegetationPotential + " natural potential");
            b.AppendLine("Elevation " + t.ElevationLevel + "/10 · " + ElevationLevelStage.Description(t.ElevationLevel));
            b.AppendLine("FOOD · " + Knowledge.Bands[t.Food] + " stock; maximum " + Knowledge.Bands[t.FoodMaximum]);
            b.AppendLine((t.Land ? "HERD FORAGE" : "AQUATIC BIOMASS") + " · " + Knowledge.Bands[t.PotentialFood] + " biomass; capacity " + Knowledge.Bands[t.PotentialMaximum] + "; about " + t.GatherablePercent + "% human-gatherable");
            b.AppendLine("Renewal " + Knowledge.Bands[t.Productivity] + " per season within the generation; " + (t.Land ? "land" : "aquatic") + " condition " + Knowledge.Bands[t.Condition] + (t.Land ? "; soil moisture " + Knowledge.Bands[t.Moisture] : ""));
            if (o.RecentOwnExtraction.TryGetValue(id, out double extracted)) b.AppendLine("Your recorded extraction last turn: " + extracted.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            b.AppendLine("WATER · " + (t.WaterBody == WaterKind.Saltwater ? "Saltwater, undrinkable; " + (t.Terrain == Terrain.Shallows ? "coastal shallows" : "open ocean") : t.FreshwaterSource == FreshwaterSource.None ? "No accessible freshwater source" : t.FreshwaterSource + " freshwater: " + Knowledge.Bands[t.Freshwater]));
            foreach (var river in t.Rivers) b.AppendLine("River edge " + river.Side + ": flow " + new[] { "", "small", "medium", "large" }[river.FlowBand] + ", width " + river.Width.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            bool gather = o.Map.Distance(o.CampTile, id) <= 1 && t.Terrain != Terrain.Ocean && t.ElevationLevel < 10;
            b.AppendLine("GATHERING · " + (t.Terrain == Terrain.Shallows ? "Passive marine harvest eligible. " : t.Terrain == Terrain.Ocean ? "Open ocean excluded. " : "Land/lake gathering. ") + (gather ? "In your camp's gathering reach." : "Outside current camp gathering reach."));
            string cultFeature = t.Cultivated ? ("Cultivated (q=" + t.Cultivation.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + (t.Irrigated ? ", irrigated canal" : "") + "). ") : "";
            b.AppendLine("FEATURES · " + (t.Oasis ? "Oasis spring (finite). " : "") + cultFeature + (t.Fishery ? "Fishery. " : "") + (!t.Oasis && !t.Cultivated && !t.Fishery ? "Unimproved" : ""));
            var occupants = Occupants(o, id); b.AppendLine("OCCUPANTS · " + occupants.Length);
            foreach (var occupant in occupants) b.AppendLine(occupant.Description);
            if (o.CivicGovernanceEnabled)
            {
                foreach (var own in o.Settlements.Where(s => s.Tile == id).OrderBy(s => s.Id))
                {
                    string focus = CivicGovernance.EffectiveFocusLabel(own.CivicFocus, own.LastEnvironmentalStratification);
                    string sanit = o.SanitationEnabled
                        ? " · Sanit " + Math.Round(own.SanitationCoverage * 100).ToString("F0", System.Globalization.CultureInfo.InvariantCulture)
                            + "% (water " + Math.Round(own.SanitationWaterRatio * 100).ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "%)"
                        : "";
                    b.AppendLine("CIVIC · C " + own.CivicComplexity.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                        + " · P " + own.CivicStratification.ToString("+0.00;-0.00;0.00", System.Globalization.CultureInfo.InvariantCulture)
                        + " · " + focus
                        + " · I_civic " + Math.Round(own.CivicCoverage * 100).ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "%"
                        + sanit
                        + " · Immigration " + own.ImmigrationPolicy);
                }
            }
            AppendExpeditionTileKnowledge(b, o, id);
            AppendOwnSettlementExpedition(b, o, id);
            foreach (var order in (queued ?? Array.Empty<Order>()).OrderBy(p => p.Entity).ThenBy(p => (int)p.Kind))
            {
                int origin = order.Entity == o.CampId ? o.CampTile
                    : o.Settlements.FirstOrDefault(s => s.Id == order.Entity)?.Tile
                    ?? o.Hunters.FirstOrDefault(h => h.Id == order.Entity)?.Tile ?? -1;
                bool prey = order.Kind == OrderKind.Hunt && o.Herds.Any(h => h.Id == order.Target && h.Tile == id);
                if (origin == id || order.Destination == id || order.Kind == OrderKind.Fish && order.Target == id || prey) b.AppendLine("QUEUED · " + order.Kind + " by group " + order.Entity + (origin == id ? " from here" : " targeting here"));
            }
            return b.ToString().TrimEnd();
        }
    }
}
