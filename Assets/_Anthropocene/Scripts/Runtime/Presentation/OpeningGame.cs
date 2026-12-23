using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Anthropocene.Simulation;
using UnityEngine;
using Terrain = Anthropocene.Simulation.Terrain;

namespace Anthropocene.Presentation
{
    /// <summary>Glyph tiles and immediate-mode controls observe the same filtered knowledge as AI.</summary>
    public sealed partial class OpeningGame : MonoBehaviour
    {
        private WorldState world;
        private AgentObservation observation;
        private readonly TurnResolver resolver = new TurnResolver(PhaseExecution.Desktop);
        private readonly AgentObservationBuilder builder = new AgentObservationBuilder();
        private readonly struct PolicyOrderKey : IEquatable<PolicyOrderKey>
        {
            public readonly int Entity;
            public readonly OrderKind Kind;
            public PolicyOrderKey(int entity, OrderKind kind) { Entity = entity; Kind = kind; }
            public bool Equals(PolicyOrderKey other) => Entity == other.Entity && Kind == other.Kind;
            public override bool Equals(object obj) => obj is PolicyOrderKey other && Equals(other);
            public override int GetHashCode() => unchecked(Entity * 397 ^ (int)Kind);
        }
        private readonly Dictionary<int, Order> planned = new Dictionary<int, Order>();
        private readonly Dictionary<PolicyOrderKey, Order> plannedPolicies = new Dictionary<PolicyOrderKey, Order>();
        private static bool IsPolicyOrder(OrderKind kind)
            => kind == OrderKind.FissionPolicy || kind == OrderKind.ImmigrationPolicy || kind == OrderKind.CivicFocus
            || kind == OrderKind.MartialFocus || kind == OrderKind.SecurityPosture
            || kind == OrderKind.TributePosture;
        private IEnumerable<Order> AllPlannedOrders()
            => planned.Values.Concat(plannedPolicies.Values).OrderBy(o => o.Entity).ThenBy(o => (int)o.Kind);
        private void ClearPlanned()
        {
            planned.Clear();
            plannedPolicies.Clear();
        }
        private Task<WorldState> generating;
        private Task saving;
        private Task<TurnRecord> resolving;
        // WP1: AI planning for the committed world while the player thinks. Advisory only; the stamp
        // check in TurnPlanner.Prepare and below discards it for any other world or turn.
        private Task<PlanningDraft> drafting;
        private string operation = "Building the world";
        private Texture2D hex;
        private GUIStyle text, title, glyph, small, button, badge, section, centered;
        private Font font;
        private TilesetDefinition[] tilesets;
        private LayeredTileRenderer tileRenderer;
        private int tilesetIndex;
        private int selected, hovered = -1, inspected = -1, center, dispatch = 8, sizeIndex, shapeIndex, players = 32;
        private float radius = 56;
        private Vector2 pan, sidebarScroll, logScroll, helpScroll;
        private string seedText = "1729", status = "Choose a world, then begin.", mode = "Inspect";
        private bool menu = true, help, debug, transitionDismissed;
        private readonly List<string> journal = new List<string>();
        private static readonly Color Ink = new Color(.035f, .044f, .043f), Panel = new Color(.075f, .086f, .082f), Paper = new Color(.86f, .86f, .78f), Gold = new Color(.91f, .69f, .33f);
        private static readonly Color MoveColor = new Color(.30f, .78f, .58f), FishColor = new Color(.28f, .70f, .88f), ProspectColor = new Color(.86f, .64f, .24f), InvalidColor = new Color(.88f, .28f, .24f);
        private static readonly string[] Sizes = { "Standard  1024 x 512", "Small  96 x 48", "Tiny  48 x 24" };
        private static readonly int[][] TribeChoices = { new[] { 8, 16, 24, 32, 48, 64, 80 }, new[] { 2, 4, 6, 8, 12, 16 }, new[] { 2, 4, 6, 8 } };
        private string SavePath => Path.Combine(Application.persistentDataPath, "opening-v7.anthro");
        public WorldState State => world;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            hex = LayeredTileRenderer.CreateHexTexture();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tilesets = TilesetCatalog.Load(); SetTileset(0);
        }
        private void SetTileset(int index) { tilesetIndex = index % tilesets.Length; tileRenderer = new LayeredTileRenderer(tilesets[tilesetIndex], hex, font); }
        private void Update()
        {
            if (saving != null && saving.IsCompleted)
            {
                status = saving.IsFaulted ? "Save failed: " + saving.Exception.GetBaseException().Message : "Saved the committed turn. Queued orders are not saved.";
                saving = null;
            }
            if (resolving != null && resolving.IsCompleted) { if (resolving.IsFaulted) status = "Turn failed: " + resolving.Exception.GetBaseException().Message; else FinishTurn(resolving.Result); resolving = null; }
            if (generating == null || !generating.IsCompleted) return;
            if (generating.IsFaulted) status = "World generation failed: " + generating.Exception.GetBaseException().Message;
            else { world = generating.Result; drafting = null; InvalidateWorldPreview(); previewOpen = previewAfterGeneration; previewAfterGeneration = false; menu = false; ClearPlanned(); journal.Clear(); lastResolutionSummary = ""; FocusCamp(); Refresh(); status = operation == "Loading the saved opening" ? "Saved opening restored." : "Your people gather automatically. Choose orders, then commit the generation."; transitionDismissed = operation == "Loading the saved opening" && (world.Camps.FirstOrDefault(c => c.Player == 0)?.Technology ?? Technology.None) != Technology.None; StartDraft(); }
            generating = null;
        }
        private void OnDestroy() { if (hex != null) Destroy(hex); InvalidateWorldPreview(); }
        private void Styles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, wordWrap = true, normal = { textColor = Paper } };
            title = new GUIStyle(text) { fontSize = 23, fontStyle = FontStyle.Bold };
            small = new GUIStyle(text) { fontSize = 12 };
            glyph = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = false };
            badge = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Ink } };
            section = new GUIStyle(small) { fontStyle = FontStyle.Bold };
            centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 14, wordWrap = true, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 8, 5, 5), normal = { textColor = Paper }, hover = { textColor = Gold } };
        }
        private void OnGUI()
        {
            Styles(); GUI.depth = -20;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (artReviewMode != 0) { DrawArtReview(); return; }
#endif
            Fill(new Rect(0, 0, Screen.width, Screen.height), Ink);
            if (resolving != null) { ResolutionScreen(); return; }
            if (menu || world == null || generating != null) { Menu(); return; }
            if (previewOpen) { DrawWorldPreview(); return; }
            GUIUtility.keyboardControl = 0;
            float side = Mathf.Min(390, Screen.width * .36f);
            var mapRect = new Rect(0, 64, Screen.width - side, Screen.height - 212);
            GUI.enabled = saving == null;
            Header(side); DrawMap(mapRect); Sidebar(new Rect(Screen.width - side, 64, side, Screen.height - 64));
            Footer(new Rect(0, Screen.height - 148, Screen.width - side, 148));
            HandleInput(mapRect);
            GUI.enabled = true;
            if (villageInspectorOpen) DrawVillageDetailedInspector();
            else if (help) Help();
            else DrawHover(mapRect);
        }
        private void NewGame()
        {
            drafting = null;
            int seed = PlaytestScenarios.Seed;
            if (scenarioIndex == 0 && !int.TryParse(seedText, out seed)) { status = "Enter a whole-number seed."; return; }
            var config = new SimulationConfig();
            var args = System.Environment.GetCommandLineArgs();
            var profile = Array.IndexOf(args, "--anthropocene-chalcolithic") >= 0
                ? "ChalcolithicOpeningConfig"
                : Array.IndexOf(args, "--anthropocene-civic-governance") >= 0
                    ? "CivicGovernanceOpeningConfig"
                    : Array.IndexOf(args, "--anthropocene-agricultural-technology") >= 0
                        ? "AgriculturalTechnologyOpeningConfig" : "OpeningConfig";
            var tuning = Resources.Load<TextAsset>(profile);
            if (tuning != null)
            {
                // Treat omitted physical horizons in older JSON tuning files as
                // legacy configuration and convert their original multipliers.
                config.GrowthReserveYears = config.MinimumStorageYears = config.MaximumStorageYears = double.NaN;
                JsonUtility.FromJsonOverwrite(tuning.text, config);
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Agriculture\"\\s*:\\s*\\{")) config.Agriculture = null;
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"SmoothCalendar\"\\s*:\\s*\\{")) config.SmoothCalendar = null;
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Civic\"\\s*:\\s*\\{")) config.Civic = null;
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Expeditions\"\\s*:\\s*\\{")) config.Expeditions = null;
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Chalcolithic\"\\s*:\\s*\\{")) config.Chalcolithic = null;
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Preservation\"\\s*:\\s*\\{")) config.Preservation = null;
                if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Kilns\"\\s*:\\s*\\{")) config.Kilns = null;
                config.MigrateMissingPhysicalFoodHorizons();
            }
            if (Array.IndexOf(args, "--expeditions") >= 0 || Array.IndexOf(args, "--anthropocene-expeditions") >= 0)
                config.Expeditions ??= new ExpeditionSettings();
            if (Array.IndexOf(args, "--chalcolithic") >= 0)
            {
                config.Chalcolithic ??= new ChalcolithicSettings();
                config.Chalcolithic.Enabled = true;
            }
            if (Array.IndexOf(args, "--warfare") >= 0 || Array.IndexOf(args, "--anthropocene-warfare") >= 0)
            {
                config.Chalcolithic ??= new ChalcolithicSettings();
                config.Chalcolithic.Enabled = true;
                config.Chalcolithic.WarfareEnabled = true;
            }
            if (Array.IndexOf(args, "--polities") >= 0 || Array.IndexOf(args, "--anthropocene-polities") >= 0)
            {
                config.Chalcolithic ??= new ChalcolithicSettings();
                config.Chalcolithic.Enabled = true;
                config.Chalcolithic.WarfareEnabled = true;
                config.Chalcolithic.PolitiesEnabled = true;
            }
            if (Array.IndexOf(args, "--governance") >= 0 || Array.IndexOf(args, "--anthropocene-governance") >= 0)
            {
                config.Chalcolithic ??= new ChalcolithicSettings();
                config.Chalcolithic.Enabled = true;
                config.Chalcolithic.WarfareEnabled = true;
                config.Chalcolithic.PolitiesEnabled = true;
                config.Chalcolithic.GovernanceEnabled = true;
            }
            if (fishingValidation || Array.IndexOf(args, "--anthropocene-fishing-validation") >= 0)
            {
                var fishingProfile = Resources.Load<TextAsset>("FishingValidationConfig");
                if (fishingProfile == null) { status = "Fishing validation profile is missing."; return; }
                JsonUtility.FromJsonOverwrite(fishingProfile.text, config);
            }
            var resourceOptions = new ResourceGenerationOptions();
            try
            {
                var resourceTuning = Resources.Load<TextAsset>("ResourceGenerationConfig");
                if (resourceTuning != null) JsonUtility.FromJsonOverwrite(resourceTuning.text, resourceOptions);
                int option = Array.IndexOf(args, "--anthropocene-resource-maximum");
                if (option >= 0)
                {
                    if (option + 1 >= args.Length || !int.TryParse(args[option + 1], out int maximum))
                        throw new ArgumentException("Resource maximum must be a whole number.");
                    resourceOptions.MaximumQuantity = maximum;
                }
                resourceOptions.Validate();
            }
            catch (ArgumentException error) { status = error.Message; return; }
            if (sizeIndex == 1) { config.Width = 96; config.Height = 48; config.StartSeparation = 9; }
            if (sizeIndex == 2) { config.Width = 48; config.Height = 24; config.StartSeparation = 6; }
            config.Players = players; config.Shape = (WorldShape)shapeIndex;
            operation = "Building plates, climate, rivers, ecology and viable starts";
            int preset = scenarioIndex;
            if (preset > 0) { PlaytestScenarios.Configure(config); seed = PlaytestScenarios.Seed; }
            generating = Task.Run(() =>
            {
                var created = new WorldGenerator().Generate(seed, config, resourceOptions);
                if (preset > 0) PlaytestScenarios.Select(created, preset);
                _ = created.TerrainMetrics; // Derived once on the generation worker, never in a render frame.
                return created;
            });
        }
        private void CycleWorldSize()
        {
            sizeIndex = (sizeIndex + 1) % Sizes.Length;
            int maximum = TribeChoices[sizeIndex][TribeChoices[sizeIndex].Length - 1];
            if (players > maximum) players = maximum;
        }
        private void CycleTribes()
        {
            var choices = TribeChoices[sizeIndex]; int next = Array.FindIndex(choices, value => value > players);
            players = next < 0 ? choices[0] : choices[next];
        }
        private void Header(float side)
        {
            Fill(new Rect(0, 0, Screen.width, 64), Panel);
            GUI.Label(new Rect(18, 12, 245, 35), "ANTHROPOCENE", title);
            var camp = world.Camps.First(c => c.Player == 0);
            string season = (world.Config.TurnDays / world.Config.DaysPerYear).ToString("0.#") + " years per turn | " + (world.Days / world.Config.DaysPerYear).ToString("0.#") + " years elapsed";
            string timeState = world.LinkedPopulation(camp) <= 0 ? "Tribe extinct" : season;
            if (drafting != null && !drafting.IsCompleted) timeState += "  |  Rivals planning...";
            string acquired = observation == null ? "" : string.Join(", ", observation.TechnologyStatuses.Where(s => s.Acquired).Select(s => TechName(s.Technology)));
            GUI.Label(new Rect(270, 12, Mathf.Max(140, Screen.width - side - 280), 46), "Turn " + world.Turn + "  |  " + timeState + "\n" + (camp.Technology == Technology.None ? "Paleolithic" : "Neolithic: " + acquired), text);
            float x = Screen.width - side + 10;
            if (Button(new Rect(x, 16, 66, 30), "Save")) Save();
            if (Button(new Rect(x + 72, 16, 66, 30), "Load")) Load();
            if (Button(new Rect(x + 144, 16, 66, 30), "Help")) help = !help;
            if (Button(new Rect(x + 216, 16, 92, 30), "Menu")) menu = true;
        }
        private Vector2 Position(int tile, Rect area)
        {
            int dr = tile / world.Config.Width - center / world.Config.Width;
            float dq = tile % world.Config.Width - center % world.Config.Width + dr * .5f;
            while (dq > world.Config.Width / 2f) dq -= world.Config.Width;
            while (dq < -world.Config.Width / 2f) dq += world.Config.Width;
            return new Vector2(area.width / 2 + dq * radius * 1.73205f + pan.x, area.height / 2 + dr * radius * 1.5f + pan.y);
        }
        private void DrawMap(Rect area)
        {
            GUI.BeginGroup(area); hovered = -1; hoveredOccupant = -1;
            Vector2 mouse = Event.current.mousePosition;
            int rowRange = Mathf.CeilToInt(area.height / (radius * 1.5f)) + 3;
            int colRange = Mathf.CeilToInt(area.width / (radius * 1.73205f)) + 3;
            int offsetRow = Mathf.RoundToInt(-pan.y / (radius * 1.5f));
            int offsetCol = Mathf.RoundToInt(-pan.x / (radius * 1.73205f) - offsetRow * .5f);
            float nearest = radius * radius;
            var camp = world.Camps.First(c => c.Player == 0);
            mapRenderEntries.Clear();
            for (int dr = offsetRow - rowRange; dr <= offsetRow + rowRange; dr++)
                for (int dq = offsetCol - colRange; dq <= offsetCol + colRange; dq++)
                {
                    int id = world.Map.At(center % world.Config.Width + dq, center / world.Config.Width + dr); if (id < 0) continue;
                    var pos = Position(id, area); if (pos.x < -radius || pos.x > area.width + radius || pos.y < -radius || pos.y > area.height + radius) continue;
                    bool visible = observation.Tiles.TryGetValue(id, out var tile);
                    var rect = new Rect(pos.x - radius * .866f, pos.y - radius, radius * 1.732f, radius * 2);
                    var visual = new TileRenderContext { Bounds = rect, Tile = visible ? tile : null, Inspected = inspected == id, Selected = SelectedTile == id, SelectedEntity = selected, MapLayer = mapLayerState.Layer };
                    if (visible)
                    {
                        if (knownTerrain != null && knownTerrain.TryGet(id, out var terrainMetric))
                        {
                            visual.Ruggedness = terrainMetric.Ruggedness;
                            visual.Hillshade = TopographicOverlay.Hillshade(terrainMetric);
                        }
                        var neighborLevels = new int?[6];
                        for (int direction = 0; direction < neighborLevels.Length; direction++)
                        {
                            int neighbor = ElevationLevelStage.Neighbor(world, id, direction);
                            if (neighbor >= 0 && observation.Tiles.TryGetValue(neighbor, out var neighborTile))
                            {
                                neighborLevels[direction] = neighborTile.ElevationLevel;
                                if (!tile.Land && neighborTile.Land) visual.ShoreEdgeMask |= 1 << ((direction + 1) % 6);
                            }
                        }
                        visual.ContourEdgeMask = LayeredTileRenderer.ContourEdgeMask(tile.ElevationLevel, neighborLevels);
                    }
                    if (visible) visual.Entities.AddRange(TileDetails.Occupants(observation, id));
                    tileRenderer.DrawTerrain(visual);
                    mapRenderEntries.Add(new MapRenderEntry { Tile = id, Position = pos, Bounds = rect, Visible = visible, Context = visual });
                }
            DrawVisibleContours(area);
            foreach (var entry in mapRenderEntries)
            {
                tileRenderer.DrawFeatures(entry.Context);
                tileRenderer.DrawFrame(entry.Context);
                bool remembered = !entry.Visible && TileDetails.IsRemembered(observation, entry.Tile);
                if (!entry.Visible && !remembered) continue;
                float distance = (mouse - entry.Position).sqrMagnitude;
                if (distance < nearest) { nearest = distance; hovered = entry.Tile; hoveredBounds = new Rect(entry.Bounds.x + area.x, entry.Bounds.y + area.y, entry.Bounds.width, entry.Bounds.height); }
                if (!entry.Visible) continue;
                for (int slot = 0; slot < Math.Min(6, entry.Context.Entities.Count); slot++)
                    if (LayeredTileRenderer.OccupantSlot(entry.Bounds, slot, entry.Context.Entities.Count).Contains(mouse)) hoveredOccupant = entry.Context.Entities[slot].Id;
                DrawPlanningTile(entry.Bounds, entry.Tile);
            }
            DrawPaths(area);
            float instructionWidth = Mathf.Min(area.width - 24, 430);
            Fill(new Rect(12, 10, instructionWidth, 32), new Color(.035f, .044f, .043f, .92f));
            GUI.Label(new Rect(24, 17, instructionWidth - 24, 22), ModeInstruction(), small);
            DrawMapLayerControls(area);
            if (world.LinkedPopulation(camp) <= 0) TransitionGameOver(new Rect(30, 55, Mathf.Min(550, area.width - 60), 225));
            else if (camp.Technology != Technology.None && !transitionDismissed) TransitionBreakthrough(new Rect(30, 55, Mathf.Min(550, area.width - 60), 275));
            GUI.EndGroup();
        }
        private void Sidebar(Rect area)
        {
            Fill(area, Panel);
            GUI.BeginGroup(area);
            sidebarScroll = GUI.BeginScrollView(new Rect(0, 0, area.width, area.height), sidebarScroll, new Rect(0, 0, area.width - 22, sidebarHeight));
            float width = area.width - 38, y = 12;
            var camp = world.Camps.First(c => c.Player == 0);
            GUI.Label(new Rect(14, y, width, 24), "YOUR TRIBE", section); y += 26;
            double annualFoodNeed = Math.Max(1, PhysicalFoodTimebase.StockForYears(world, world.LinkedPopulation(camp), 1));
            double reserveYears = camp.Food / annualFoodNeed, storageYears = PhysicalFoodTimebase.NaturalStorageYears(world, camp.Tile);
            string hunger = camp.DeficitTurns > 0 ? "\nHunger warning: " + camp.DeficitTurns + " player turn" + (camp.DeficitTurns == 1 ? "" : "s") + " in deficit" : world.Turn == 1 ? "\nInitial food reserve is protected" : "\nNo unresolved food deficit";
            GUI.Label(new Rect(14, y, width, 78), world.LinkedPopulation(camp) + " people  |  " + camp.Population + " at camp (" + camp.GathererPopulation + " gathering)\nReserve: " + reserveYears.ToString("0.0") + " years (" + Knowledge.Bands[observation.FoodCondition] + ")\nLocal storage ceiling: " + storageYears.ToString("0.0") + " years" + hunger, text); y += 90;

            Fill(new Rect(10, y, width + 8, 62), new Color(.14f, .16f, .14f));
            GUI.Label(new Rect(20, y + 7, width - 12, 24), "SELECTED  ·  " + (selected == camp.Id && camp.IsVillage ? "VILLAGE" : SelectedName), section);
            var selectedHunter = observation.Hunters.FirstOrDefault(h => h.Id == selected);
            string selectedDetail = selected == camp.Id
                ? (camp.IsVillage ? camp.Population + " people · village · QoL " + (camp.QoL * 100).ToString("F0") + "% · moving abandons fields" : camp.Population + " people · movement " + observation.CampMovement + " · gathers automatically")
                : selectedHunter != null
                    ? selectedHunter.Population + " hunters · move " + observation.HunterMovement + " · auto-hunts on contact · " + (selectedHunter.InSupply ? "supplied" : "carrying provisions")
                    : "Unit " + selected;
            GUI.Label(new Rect(20, y + 32, width - 12, 22), selectedDetail, small); y += 70;

            GUI.Label(new Rect(14, y, width, 22), "UNIT STACK / ROSTER", section); y += 24;
            if (Button(new Rect(14, y, width, 34), (selected == camp.Id ? "◆  " : "◇  ") + (camp.IsVillage ? "⌂  Village  ·  tile " : "@  Camp  ·  tile ") + camp.Tile)) { SelectUnit(camp.Id, camp.Tile); } y += 40;
            foreach (var h in observation.Hunters)
            {
                if (Button(new Rect(14, y, width, 34), (selected == h.Id ? "◆  " : "◇  ") + "h  Hunters " + h.Id + "  ·  " + h.Population + " people  ·  tile " + h.Tile)) { SelectUnit(h.Id, h.Tile); } y += 40;
            }

            y += 6; GUI.Label(new Rect(14, y, width, 23), "COMMANDS  ·  " + mode.ToUpperInvariant(), section); y += 26;
            if (selected == camp.Id && CultivationEconomy.EconomyEnabled(world, camp))
            {
                if (Button(new Rect(14, y, width, 36), "MANAGE ECONOMY [Double-Click]", true))
                {
                    villageInspectorOpen = true;
                    villageInspectorCampId = camp.Id;
                }
                y += 42;
            }
            if (Button(new Rect(14, y, width, 36), mode == "Move" ? "◆ MOVE [M]  ·  choose a green tile" : "◇ MOVE [M]  ·  preview range", mode == "Move")) BeginMode("Move"); y += 42;
            if (selected == camp.Id)
            {
                int maxGatherers = WarfareEconomy.Enabled(world) || camp.Captives > 0 ? WarfareEconomy.FreeGatherers(camp) : camp.GathererPopulation;
                int availPop = WarfareEconomy.Enabled(world) || camp.Captives > 0 ? WarfareEconomy.FreePopulation(camp) : camp.Population;
                int maximum = Math.Max(0, Math.Min(maxGatherers, availPop - world.Config.MinimumCamp));
                dispatch = Mathf.Clamp(dispatch, 1, Math.Max(1, maximum));
                bool controls = GUI.enabled; GUI.enabled = controls && maximum > 0;
                if (Button(new Rect(14, y, 38, 32), "−")) dispatch = Math.Max(1, dispatch - 1);
                GUI.Label(new Rect(61, y + 5, width - 108, 25), maximum > 0 ? dispatch + " people" : "Camp minimum reached", centered);
                if (Button(new Rect(14 + width - 38, y, 38, 32), "+")) dispatch = Math.Min(maximum, dispatch + 1); y += 38;
                if (Button(new Rect(14, y, width, 38), "DISPATCH [D]  ·  form a hunter group")) Queue(new Order(OrderKind.Dispatch, camp.Id, population: dispatch));
                GUI.enabled = controls; y += 42;
                GUI.Label(new Rect(14, y, width, 44), maximum > 0 ? "Spawns at the camp after this generation resolves; the new group can receive orders next generation." : "Unavailable: dispatch must leave at least " + world.Config.MinimumCamp + " people at camp.", small); y += 50;
            }
            else
            {
                var expedition = observation.Hunters.FirstOrDefault(h => h.Id == selected);
                if (expedition != null)
                {
                    string supply = expedition.InSupply ? "Supplied by camp (path range " + observation.SupplyRange + ")." : "Beyond supply: provisions " + Knowledge.Bands[expedition.Provisions] + "; local foraging supports immediate survival.";
                    if (expedition.DeficitTurns > 0) supply += " Hungry for " + expedition.DeficitTurns + " generation" + (expedition.DeficitTurns == 1 ? "." : "s.");
                    supply += "\n" + PlannedSupplyWarning(expedition);
                    GUI.Label(new Rect(14, y, width, 72), supply, small); y += 76;
                    if (observation.ExpeditionsEnabled && expedition.ScoutObjective != ScoutObjective.None)
                    {
                        string scoutState = "Scout: " + expedition.ScoutObjective + (expedition.ScoutHomeReturn ? " (returning)" : expedition.ScoutTargetTile >= 0 ? " -> tile " + expedition.ScoutTargetTile : "");
                        GUI.Label(new Rect(14, y, width, 22), scoutState, small); y += 24;
                    }
                }
                GUI.Label(new Rect(14, y, width, 38), "AUTO-HUNT  ·  End the generation on a wild herd tile.", small); y += 42;
                if (Button(new Rect(14, y, width, 36), mode == "Fish" ? "◆ FISH [F]  ·  choose blue water" : "◇ FISH [F]  ·  preview targets", mode == "Fish")) BeginMode("Fish"); y += 42;
                if (observation.ExpeditionsEnabled)
                {
                    int prospectRadius = world.Config.Expeditions?.ProspectRadius ?? 1;
                    if (Button(new Rect(14, y, width, 36), mode == "Prospect" ? "◆ PROSPECT [P]  ·  choose tile (or self)" : "◇ PROSPECT [P]  ·  survey radius " + prospectRadius, mode == "Prospect")) BeginMode("Prospect"); y += 42;
                    int priorDest = planned.TryGetValue(selected, out var priorHunterOrder) && priorHunterOrder.Destination >= 0 ? priorHunterOrder.Destination : -1;
                    if (Button(new Rect(14, y, width, 34), priorDest >= 0 ? "PROSPECT AT TILE " + priorDest + "  ·  replaces hunt/fish" : "PROSPECT HERE  ·  replaces hunt/fish"))
                        Queue(new Order(OrderKind.Prospect, selected, destination: priorDest));
                    y += 40;
                }
                var reintegrate = new Order(OrderKind.Reintegrate, selected, camp.Id);
                string reintegrateError = resolver.Validate(world, 0, reintegrate, new HashSet<int>(observation.Tiles.Keys));
                bool controls = GUI.enabled; GUI.enabled = controls && reintegrateError == null;
                if (Button(new Rect(14, y, width, 36), "REINTEGRATE [R]  ·  join source camp")) Queue(reintegrate);
                GUI.enabled = controls; y += 40;
                if (reintegrateError != null) { GUI.Label(new Rect(14, y, width, 34), "Unavailable: " + reintegrateError, small); y += 38; }
            }

            bool hasOrdinary = planned.TryGetValue(selected, out var selectedOrder);
            var selectedPolicies = plannedPolicies.Values.Where(o => o.Entity == selected).OrderBy(o => (int)o.Kind).ToArray();
            bool hasOrder = hasOrdinary || selectedPolicies.Length > 0, available = GUI.enabled;
            GUI.enabled = available && hasOrder;
            if (Button(new Rect(14, y, width, 32), "CANCEL SELECTED ORDER [Backspace]")) CancelSelectedOrder();
            GUI.enabled = available; y += 38;
            string selectedQueueSummary = hasOrder
                ? "Selected queue: " + string.Join(" · ", (hasOrdinary ? new[] { selectedOrder } : Array.Empty<Order>()).Concat(selectedPolicies).Select(Describe)) + ". Choosing another command replaces it."
                : "Selected queue: hold position. Choosing a command adds it.";
            float selectedQueueHeight = Mathf.Max(42, small.CalcHeight(new GUIContent(selectedQueueSummary), width) + 6);
            GUI.Label(new Rect(14, y, width, selectedQueueHeight), selectedQueueSummary, small); y += selectedQueueHeight + 6;

            GUI.Label(new Rect(14, y, width, 22), "ORDER QUEUE", section); y += 24;
            var queuedOrders = AllPlannedOrders().ToArray();
            if (queuedOrders.Length == 0) { GUI.Label(new Rect(14, y, width, 24), "No explicit orders", small); y += 28; }
            foreach (var order in queuedOrders)
            {
                GUI.Label(new Rect(14, y, width, 36), "◆ " + UnitName(order.Entity) + "  ·  " + Describe(order), small); y += 38;
            }

            string commit = CommitPreview(); float commitHeight = small.CalcHeight(new GUIContent(commit), width);
            Fill(new Rect(10, y, width + 8, commitHeight + 68), new Color(.13f, .145f, .12f));
            GUI.Label(new Rect(20, y + 8, width - 12, commitHeight), commit, small); y += commitHeight + 14;
            GUI.enabled = saving == null && world.LinkedPopulation(camp) > 0;
            if (Button(new Rect(14, y, width, 44), "COMMIT ORDERS / END GENERATION  [Enter]", true)) EndTurn(); GUI.enabled = saving == null; y += 58;

            if (!string.IsNullOrEmpty(lastResolutionSummary))
            {
                GUI.Label(new Rect(14, y, width, 22), "LAST RESOLUTION", section); y += 24;
                float resultHeight = text.CalcHeight(new GUIContent(lastResolutionSummary), width);
                GUI.Label(new Rect(14, y, width, resultHeight), lastResolutionSummary, text); y += resultHeight + 12;
            }
            GUI.Label(new Rect(14, y, width, 26), "WAYS OF LIVING", section); y += 28;
            foreach (Domain domain in Enum.GetValues(typeof(Domain)))
            {
                var discovery = observation.TechnologyStatuses[(int)domain];
                double progress = PracticeEffects.Progress(world.Config, camp, domain);
                string label = progress < .25 ? "Unpracticed" : progress < .5 ? "Taking root" : progress < .8 ? "Practiced" : "Well established";
                double ramp = PracticeEffects.Ramp(world.Config, camp, domain);
                string effect = domain == Domain.Hunting ? " · meat +" + Math.Round(100 * world.Config.HuntingYieldBonus * ramp) + "%" : " · impact -" + Math.Round(100 * (domain == Domain.Gathering ? world.Config.GatheringImpactReduction : world.Config.FishingImpactReduction) * ramp) + "%";
                GUI.Label(new Rect(14, y, width, 26), domain + ": " + label + effect, text); y += 27;
                string discoveryText = discovery.Acquired ? TechName(discovery.Technology) + " acquired" : discovery.Progress.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "/" + discovery.Threshold.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " toward " + TechName(discovery.Technology) + " · " + discovery.BlockedReason;
                float discoveryHeight = small.CalcHeight(new GUIContent(discoveryText), width - 10) + 3;
                GUI.Label(new Rect(24, y, width - 10, discoveryHeight), discoveryText, small); y += discoveryHeight;
            }
            y += 12; DrawDemographics(ref y, width);
            int target = inspected >= 0 ? inspected : hovered;
            if (target >= 0 && observation.Tiles.TryGetValue(target, out var tile))
            {
                GUI.Label(new Rect(14, y, width, 42), tile.Environment.ToString().ToUpperInvariant() + " / " + tile.Relief + (tile.Oasis ? " / OASIS" : ""), small); y += 44;
                string water = tile.WaterBody == WaterKind.Saltwater ? "Saltwater - undrinkable\nFreshwater: none" : "Freshwater: " + Knowledge.Bands[tile.Freshwater] + " (" + tile.FreshwaterSource + ")";
                string rivers = tile.Rivers.Count == 0 ? "" : "\nRiver boundary: " + (tile.Rivers.Max(r => r.FlowBand) == 1 ? "small channel" : tile.Rivers.Max(r => r.FlowBand) == 2 ? "river" : "wide river");
                string featureStatus = tile.Cultivated ? ("Cultivated land (q=" + tile.Cultivation.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + (tile.Irrigated ? ", irrigated canal" : "") + ")") : tile.Fishery ? "Coastal fishery" : tile.Oasis ? "Finite oasis spring; depletion matters" : tile.Aquatic ? "Shore fishing available" : tile.Environment == EnvironmentKind.Ocean ? "Open ocean: opening harvest excluded" : "Wild landscape";
                string vegetation = tile.Land ? tile.NaturalVegetationRetention <= 0
                    ? "Standing natural cover: none (0% of ecological " + tile.CurrentVegetation + " service retained)\n"
                    : "Standing natural cover: " + Vegetation.Label(tile.Environment, tile.EffectiveVegetation, tile.River) + " · " + Math.Round(tile.NaturalVegetationRetention * 100) + "% of ecological " + tile.CurrentVegetation + " service retained\n"
                    : "Plankton/algae: " + tile.CurrentVegetation + " / " + tile.NaturalVegetationPotential + " natural potential\n";
                string terrainDetails = "";
                if (knownTerrain != null && knownTerrain.TryGet(target, out var metric))
                    terrainDetails = (AltitudeClimate.Physical(world.Config) ? "\nAltitude: " + AltitudeClimate.Meters(world.Config, metric.Elevation).ToString("N0") + " m relative to sea level" : "")
                        + "\nContinuous height: " + metric.Elevation.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " normalized · slope " + metric.Slope.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) +
                        "\n" + (metric.Complete ? "Ruggedness" : "Observed ruggedness") + ": " + metric.Ruggedness.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "/100" +
                        (metric.Complete ? "" : " (partial " + metric.Samples + "/" + metric.NeighborhoodSamples + " known cells)");
                string ecologyDetails = "Elevation " + tile.ElevationLevel + "/10: " + ElevationLevelStage.Description(tile.ElevationLevel) + terrainDetails + "\n" + vegetation + "Gatherable food: " + Knowledge.Bands[tile.Food] + "\n" + (tile.Land ? "Herd forage: " : "Aquatic biomass: ") + Knowledge.Bands[tile.PotentialFood] + " (" + tile.GatherablePercent + "% human-accessible)\n" + water + "\nRenewal: " + Knowledge.Bands[tile.Productivity] + " · " + (tile.Land ? "land" : "aquatic") + " condition: " + Knowledge.Bands[tile.Condition] + rivers + "\n" + featureStatus;
                float ecologyHeight = text.CalcHeight(new GUIContent(ecologyDetails), width) + 8;
                GUI.Label(new Rect(14, y, width, ecologyHeight), ecologyDetails, text); y += ecologyHeight;
                DrawStack(target, ref y, width);
                if (debug) GUI.Label(new Rect(14, y, width, 75), "DEVELOPER: tile " + target + "\nFood " + LazyEcology.ProjectEcology(world, target, world.Days).Food.ToString("F2") + " / water " + LazyEcology.ProjectEcology(world, target, world.Days).Freshwater.ToString("F2"), small);
            }
            else if (target >= 0 && TileDetails.IsRemembered(observation, target))
            {
                string rememberedDetails = TileDetails.DescribeRemembered(observation, target);
                float rememberedHeight = text.CalcHeight(new GUIContent(rememberedDetails), width) + 8;
                GUI.Label(new Rect(14, y, width, rememberedHeight), rememberedDetails, text); y += rememberedHeight;
            }
            else GUI.Label(new Rect(14, y, width, 50), "Hover or click a visible or remembered tile to inspect its resources and occupants.", text);
            sidebarHeight = Mathf.Max(area.height, y + 100); GUI.EndScrollView(); GUI.EndGroup();
        }
        private void Footer(Rect area)
        {
            Fill(area, new Color(.065f, .078f, .071f));
            GUI.Label(new Rect(area.x + 16, area.y + 7, area.width - 32, 32), "SELECTED: " + SelectedName.ToUpperInvariant() + "    |    MODE: " + mode.ToUpperInvariant(), section);
            string feedback = status;
            if (hovered >= 0 && (mode == "Move" || mode == "Fish" || mode == "Prospect"))
            {
                if (TryTargetOrder(hovered, out _, out string error)) feedback = "Valid target: click to queue. The highlighted path is the route for this generation.";
                else feedback = "Unavailable here: " + error;
            }
            GUI.Label(new Rect(area.x + 16, area.y + 35, area.width - 32, 37), feedback, text);
            GUI.Label(new Rect(area.x + 16, area.y + 74, area.width - 32, 27), "ON COMMIT  ·  " + CommitPreview(), small);
            logScroll = GUI.BeginScrollView(new Rect(area.x + 12, area.y + 104, area.width - 24, 38), logScroll, new Rect(0, 0, area.width - 44, Mathf.Max(38, journal.Count * 21)));
            for (int i = 0; i < journal.Count; i++) GUI.Label(new Rect(4, i * 21, area.width - 55, 22), journal[i], small);
            GUI.EndScrollView();
        }
        private void HandleInput(Rect mapArea)
        {
            var e = Event.current; if (help || saving != null || generating != null) return;
            if (villageInspectorOpen)
            {
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
                {
                    villageInspectorOpen = false;
                    e.Use();
                }
                return;
            }
            if (e.type == EventType.ScrollWheel && mapArea.Contains(e.mousePosition)) { radius = Mathf.Clamp(radius - e.delta.y * 2, 20, 96); e.Use(); }
            if (e.type == EventType.MouseDrag && e.button == 2 && mapArea.Contains(e.mousePosition)) { pan += e.delta; e.Use(); }
            if (e.type == EventType.MouseDown && mapArea.Contains(e.mousePosition) && hovered >= 0)
            {
                inspected = hovered;
                if (e.clickCount == 2 && e.button == 0)
                {
                    var clickedCamp = world.Camps.FirstOrDefault(c => c.Player == 0 && c.Tile == hovered);
                    if (clickedCamp != null && CultivationEconomy.EconomyEnabled(world, clickedCamp))
                    {
                        villageInspectorOpen = true;
                        villageInspectorCampId = clickedCamp.Id;
                        e.Use();
                        return;
                    }
                }
                if (e.button == 1) Queue(new Order(OrderKind.Move, selected, destination: hovered));
                else if (mode == "Move" || mode == "Fish" || mode == "Prospect")
                {
                    if (TryTargetOrder(hovered, out var candidate, out string error)) Queue(candidate);
                    else status = "Unavailable: " + error;
                }
                else
                {
                    if (observation.Tiles.ContainsKey(hovered)) SelectOccupant(hovered, hoveredOccupant);
                }
                e.Use();
            }
            if (e.type != EventType.KeyDown) return;
            switch (e.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.Space: EndTurn(); break;
                case KeyCode.M: BeginMode("Move"); break;
                case KeyCode.H: status = "Hunting is automatic when an established hunter group shares a tile with a wild herd."; break;
                case KeyCode.F: BeginMode("Fish"); break;
                case KeyCode.P: BeginMode("Prospect"); break;
                case KeyCode.C: FocusCamp(); break;
                case KeyCode.D: if (selected == observation.CampId) Queue(new Order(OrderKind.Dispatch, selected, population: dispatch)); else status = "Select the camp before dispatching a new group."; break;
                case KeyCode.R: if (SelectedIsHunter) Queue(new Order(OrderKind.Reintegrate, selected, observation.CampId)); else status = "Select a hunter group to reintegrate."; break;
                case KeyCode.Backspace: CancelSelectedOrder(); break;
                case KeyCode.Escape: BeginMode("Inspect"); status = "Inspection mode. No queued orders were changed."; break;
                case KeyCode.F3: debug = !debug; break;
                case KeyCode.V: SetTileset(tilesetIndex + 1); status = "Tileset: " + tilesets[tilesetIndex].Name; break;
                case KeyCode.Alpha1: SelectMapLayer(PlayerMapLayer.Terrain); break;
                case KeyCode.Alpha2: SelectMapLayer(PlayerMapLayer.Topography); break;
                case KeyCode.Alpha3: SelectMapLayer(PlayerMapLayer.Ruggedness); break;
                case KeyCode.G: if (mapLayerState.Layer != PlayerMapLayer.Terrain) ToggleContourDensity(); else return; break;
                case KeyCode.K: if (mapLayerState.Layer == PlayerMapLayer.Ruggedness) ToggleRuggednessContours(); else return; break;
                case KeyCode.LeftArrow: pan.x += 40; break;
                case KeyCode.RightArrow: pan.x -= 40; break;
                case KeyCode.UpArrow: pan.y += 40; break;
                case KeyCode.DownArrow: pan.y -= 40; break;
                default: return;
            }
            e.Use();
        }
        private void QueuePolicyOrder(Order order)
        {
            if (order == null || saving != null || world.LinkedPopulation(world.Camps.First(c => c.Player == 0)) <= 0) return;
            string error = resolver.Validate(world, 0, order, new HashSet<int>(observation.Tiles.Keys));
            if (error != null) { status = "Unavailable: " + error; return; }
            var key = new PolicyOrderKey(order.Entity, order.Kind);
            string previous = plannedPolicies.TryGetValue(key, out var prior) ? Describe(prior) : null;
            plannedPolicies[key] = order.Copy();
            status = PlanningPath.QueueMessage(previous, Describe(order)) + " It will resolve only when you commit the generation.";
        }
        private void CancelPolicyOrder(int entity, OrderKind kind, string committedLabel)
        {
            var key = new PolicyOrderKey(entity, kind);
            if (plannedPolicies.Remove(key))
                status = "Reverted queued policy change; keeping " + committedLabel + ".";
        }
        private void Queue(Order order)
        {
            if (order == null) return;
            if (IsPolicyOrder(order.Kind)) { QueuePolicyOrder(order); return; }
            if (saving != null || world.LinkedPopulation(world.Camps.First(c => c.Player == 0)) <= 0) return;
            string error = resolver.Validate(world, 0, order, new HashSet<int>(observation.Tiles.Keys));
            if (error != null) { status = "Unavailable: " + error; return; }
            string previous = planned.TryGetValue(order.Entity, out var prior) ? Describe(prior) : null;
            planned[order.Entity] = order.Copy();
            status = PlanningPath.QueueMessage(previous, Describe(order)) + " It will resolve only when you commit the generation.";
            mode = "Inspect";
        }
        private void EndTurn()
        {
            if (saving != null || world.LinkedPopulation(world.Camps.First(c => c.Player == 0)) <= 0) return;
            resolvingSummary = CommitPreview();
            var playerOrders = AllPlannedOrders().Select(o => o.Copy()).ToList();
            var committed = world; var pendingDraft = drafting; drafting = null;
            resolving = Task.Run(() =>
            {
                PlanningDraft draft = null;
                if (pendingDraft != null)
                {
                    // Wait for the same-world draft; a faulted or mismatched draft is ignored and the turn plans as before.
                    try { draft = pendingDraft.Result; } catch (AggregateException) { draft = null; }
                    if (draft != null && !draft.Matches(committed)) draft = null;
                }
                PlanningResult ai;
                if (draft != null)
                {
                    // Copy the draft's dictionary so the shared draft is never mutated by the player's orders.
                    ai = new PlanningResult { Traces = new List<DecisionTrace>(draft.Ai.Traces) };
                    foreach (var pair in draft.Ai.Orders) ai.Orders[pair.Key] = pair.Value;
                }
                else ai = AiPlanning.Decide(committed, PhaseExecution.Desktop, 0);
                ai.Orders[0] = playerOrders;
                var prepared = TurnPlanner.Prepare(committed, ai.Orders, ai.Traces, PhaseExecution.Desktop, draft);
                return resolver.Resolve(committed, prepared);
            });
        }
        private void FinishTurn(TurnRecord record)
        {
            var ownIds = new HashSet<int>(observation.Hunters.Select(h => h.Id)) { observation.CampId }; int turn = record.Turn;
            var outcomes = new List<string>();
            foreach (var ownOrder in planned.Values)
            {
                int location = ownOrder.Entity == observation.CampId ? world.Camps.First(c => c.Player == 0).Tile : world.Hunters.FirstOrDefault(h => h.Id == ownOrder.Entity)?.Tile ?? -1;
                bool moved = ownOrder.Destination < 0 || location == ownOrder.Destination;
                if (!moved) { journal.Add("Turn " + turn + ": your planned movement was blocked."); outcomes.Add(UnitName(ownOrder.Entity) + " movement was blocked"); }
                else if (ownOrder.Destination >= 0) outcomes.Add(UnitName(ownOrder.Entity) + " reached tile " + ownOrder.Destination);
                if (ownOrder.Kind == OrderKind.Fish)
                {
                    bool success = record.Transfers.Any(t => t.Entity == ownOrder.Entity && t.Kind == "Fishing" && t.Food > 0);
                    outcomes.Add("Hunters " + ownOrder.Entity + (success ? " caught fish" : " caught no fish"));
                }
                if (ownOrder.Kind == OrderKind.Prospect)
                    outcomes.Add("Hunters " + ownOrder.Entity + " prospected around tile " + (location >= 0 ? location.ToString() : "destination"));
                if (ownOrder.Kind == OrderKind.Dispatch) { journal.Add("Turn " + turn + ": " + ownOrder.Population + " people formed a hunter group."); outcomes.Add(ownOrder.Population + " people formed a new hunter group at camp"); }
                if (ownOrder.Kind == OrderKind.Reintegrate) outcomes.Add(world.Hunters.Any(h => h.Id == ownOrder.Entity) ? "Hunters " + ownOrder.Entity + " could not reintegrate" : "Hunters " + ownOrder.Entity + " rejoined the camp");
            }
            foreach (var policyOrder in plannedPolicies.Values.OrderBy(o => o.Entity).ThenBy(o => (int)o.Kind))
                outcomes.Add(UnitName(policyOrder.Entity) + ": " + Describe(policyOrder));
            var previousTechnologies = observation.TechnologyStatuses.Where(s => s.Acquired).Select(s => s.Technology).ToArray();
            ClearPlanned(); Refresh();
            // Never show the authoritative global event log to the player: it contains hidden rival activity.
            var ownTransfers = record.Transfers.Where(t => ownIds.Contains(t.Entity)).ToArray();
            foreach (var hunt in ownTransfers.Where(t => t.Kind == "Hunting" && t.Food > 0).GroupBy(t => t.Entity).OrderBy(group => group.Key))
                outcomes.Add("Hunters " + hunt.Key + " automatically hunted " + hunt.Sum(t => t.Food).ToString("F0") + " food");
            bool gathered = ownTransfers.Any(t => t.Kind.Contains("gathering") || t.Kind == "Gathering");
            bool hunted = ownTransfers.Any(t => t.Kind == "Hunting" && t.Food > 0), fished = ownTransfers.Any(t => t.Kind == "Fishing" && t.Food > 0);
            var player = world.Camps.First(c => c.Player == 0);
            if (record.ExpeditionReports != null)
                foreach (var expRep in record.ExpeditionReports.Where(r => r != null && r.Camp == player.Id))
                    journal.Add("Turn " + turn + ": Expedition (" + expRep.Status + ") " + expRep.Material + " @ tile " + expRep.Tile + ", crew " + expRep.Crew + ", delivered " + expRep.Delivered.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + ".");
            var discoveries = observation.TechnologyStatuses.Where(s => s.Acquired && !previousTechnologies.Contains(s.Technology)).Select(s => TechName(s.Technology)).ToArray();
            if (discoveries.Length > 0) journal.Add("Turn " + turn + ": Your people discovered " + string.Join(", ", discoveries) + ". These capabilities are available next generation.");
            int grown = record.PopulationChanges.Where(c => c.Camp == player.Id && c.Count > 0).Sum(c => c.Count);
            int died = -record.PopulationChanges.Where(c => c.Camp == player.Id && c.Count < 0).Sum(c => c.Count);
            var demography = record.Demographics.First(d => d.Camp == player.Id); journal.Add("Turn " + turn + ": " + demography.Explanation); journal.Add("Food: land " + demography.TerrestrialFood.ToString("F0") + ", passive marine " + demography.MarineFood.ToString("F0") + ", total received " + demography.FoodReceived.ToString("F0") + " / required " + demography.FoodRequired.ToString("F0"));
            lastResolutionSummary = "Generation " + turn + ": " + demography.StartingPopulation + " + " + demography.Additions + " additions − " + demography.Deaths + " deaths = " + demography.EndingPopulation + " people. " + (outcomes.Count == 0 ? "No explicit orders; units held position." : string.Join(" · ", outcomes)) + " " + demography.Explanation;
            if (grown > 0) journal.Add("Turn " + turn + ": nutrition and reserves supported net growth of " + grown + " people.");
            if (died > 0) journal.Add("Turn " + turn + ": " + died + " people died from sustained hunger.");
            foreach (var supply in record.Logistics.Where(l => l.Camp == player.Id))
            {
                if (supply.RetainedHarvest > 0) journal.Add("Hunters " + supply.Hunter + " kept their harvest beyond the camp's supply range.");
                if (supply.Overflow > 0) journal.Add("Hunters " + supply.Hunter + " could not carry all their harvest.");
                if (supply.Deposited > 0 && supply.ProvisionsLoaded == 0) journal.Add("Hunters " + supply.Hunter + " delivered provisions to the camp.");
            }
            bool hungry = demography.DeficitSteps > 0;
            journal.Add("Turn " + turn + ": " + (gathered ? "gathered wild food" : "gathering yielded little") + (hunted ? ", successful hunt" : "") + (fished ? ", brought in fish" : "") + ". " + (hungry ? "Some people went hungry." : "Everyone was fed."));
            logScroll.y = 100000;
            if (player.IsVillage)
            {
                if (player.VillageTurns == 1)
                {
                    journal.Add("Turn " + turn + ": With mature cultivated fields established, your camp has become an agricultural Village.");
                    status = "Village established! Click MANAGE VILLAGE in the sidebar or double-click the village to allocate workforce and manage workshops.";
                }
                else
                {
                    status = "Agricultural Village. Manage cultivation and craft workshops in the Village Inspector.";
                }
            }
            else
            {
                status = player.Technology == Technology.None ? "A new generation. Inspect the land and plan your next orders." : "A new generation. Inspect your capabilities and plan your next orders.";
            }
            if (discoveries.Length > 0) status = "Discovered " + string.Join(", ", discoveries) + ". New capabilities are ready for the next plan.";
            if (record.Events.Any(e => e.StartsWith("Village " + player.Id + " abandoned its fields", StringComparison.Ordinal)))
            {
                journal.Add("Turn " + turn + ": Your village moved. Its former fields and fixed housing did not move with it; food and QoL now reflect the new camp site.");
                status = "Village abandoned. Former fields and fixed housing no longer support this camp.";
            }
            if (!world.Hunters.Any(h => h.Id == selected)) selected = player.Id;
            StartDraft();
        }
        // Plan the AI players on a worker for the newly committed world. Caches attached to the world
        // are created here on the main thread first so the worker only reads shared state.
        private void StartDraft()
        {
            drafting = null;
            if (world == null) return;
            var committed = world;
            TurnPlanner.Prewarm(committed);
            drafting = Task.Run(() => TurnPlanner.Draft(committed, 0, PhaseExecution.Desktop));
        }
        private void Refresh() { observation = builder.Build(world, 0); RefreshTerrainPresentation(); if (!observation.Tiles.ContainsKey(inspected) && !TileDetails.IsRemembered(observation, inspected)) inspected = -1; }
        private void FocusCamp() { var camp = world.Camps.First(c => c.Player == 0); center = camp.Tile; selected = camp.Id; pan = Vector2.zero; mode = "Inspect"; }
        private void Save()
        {
            if (saving != null) return;
            string directory = Application.persistentDataPath, path = SavePath; var committed = world;
            var pendingDraft = drafting;
            status = "Saving this turn...";
            // Orders stay disabled while the worker reads this committed state.
            saving = Task.Run(() =>
            {
                if (pendingDraft != null) try { pendingDraft.GetAwaiter().GetResult(); } catch { }
                Directory.CreateDirectory(directory); string temporary = path + ".tmp";
                try
                {
                    using (var output = File.Create(temporary)) SaveCodec.Save(committed, output);
                    if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
                }
                catch
                {
                    try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
                    throw;
                }
            });
        }
        private void Load()
        {
            if (saving != null || generating != null) return;
            drafting = null;
            previewAfterGeneration = false; string path = SavePath; operation = "Loading the saved opening";
            generating = Task.Run(() =>
            {
                WorldState loaded;
                using (var input = File.OpenRead(path)) loaded = SaveCodec.Load(input);
                _ = loaded.TerrainMetrics;
                return loaded;
            });
        }
        private void TransitionGameOver(Rect rect)
        {
            Fill(rect, Panel);
            GUI.Label(new Rect(rect.x + 18, rect.y + 16, rect.width - 36, 38), "The camp has fallen silent", title);
            string body = "Your people could not sustain themselves. A different route or division of labor may change their fate.";
            GUI.Label(new Rect(rect.x + 18, rect.y + 62, rect.width - 36, 95), body, text);
            if (Button(new Rect(rect.x + 18, rect.y + 175, rect.width - 36, 32), "Explore another beginning")) menu = true;
        }
        private void TransitionBreakthrough(Rect rect)
        {
            Fill(rect, Panel); var camp = world.Camps.First(c => c.Player == 0);
            GUI.Label(new Rect(rect.x + 18, rect.y + 16, rect.width - 36, 38), "A new way of living · The Neolithic Era", title);
            string body = "Through generations of practice, your people discovered " + TechName(camp.Technology) + "!" + (CultivationEconomy.EconomyEnabled(world, camp) ? "\n\nThis capability enables settlement workforce planning. Managed herds use the same Economy controls; Agriculture adds cultivation; feature-enabled Watercraft adds resident Fishing when a legal ground is available. Crafts require useful demand, real materials, tools and labor. Queue an economic plan to manage these choices." : "\n\nYour new capability carries your existing way of life forward. Agriculture and its settlement economy require their own discovery.");
            if (camp.ForcedTransition) body += " Your balanced experience carries forward, with a bonus toward " + (Domain)camp.SecondaryDomain + ".";
            GUI.Label(new Rect(rect.x + 18, rect.y + 62, rect.width - 36, 120), body, text);
            if (Button(new Rect(rect.x + 18, rect.y + 190, rect.width - 36, 36), "CONTINUE PLAYING (NEOLITHIC)", true))
            {
                transitionDismissed = true;
                selected = camp.Id;
                inspected = camp.Tile;
                mode = "Inspect";
                villageInspectorOpen = CultivationEconomy.EconomyEnabled(world, camp);
                villageInspectorCampId = camp.Id;
            }
            if (Button(new Rect(rect.x + 18, rect.y + 232, rect.width - 36, 28), "Explore another beginning")) menu = true;
        }
        private void Help()
        {
            float width = Mathf.Min(660, Screen.width - 50); var r = new Rect((Screen.width - width) / 2, 80, width, Mathf.Min(520, Screen.height - 110));
            Fill(r, new Color(.12f, .14f, .12f));
            GUI.Label(new Rect(r.x + 20, r.y + 15, width - 40, 38), "READING THE LAND", title);
            string helpText =
                "Tent: camp (gold yours, red rival). Spear: hunters.\nHoofed silhouette: wild herd; tether badge: domestic herd.\nGround shows climate. Vegetation: Low = no trees; Medium = one tree; High = three trees.\nVegetation detail is hidden at distant zoom.\nTerrain [1] keeps gameplay elevation bands. Topography [2] uses continuous height contours and hillshade. Ruggedness [3] shows local departure from a fitted incline on a fixed 0–100 scale. G switches Normal/Fine contour density; K toggles contour context on Ruggedness. Zooming out removes minor detail without moving retained contours.\nMerged terrain contours: elevation 1-10; shared edges at equal height disappear; X Impassable peak; o Oasis; w Freshwater\nRivers follow tile edges and remain above map overlays. Sea tiles contain undrinkable saltwater.\n\nDots beneath symbols show food from Depleted (one) to Abundant (five). Select a tile for food, water, ruggedness and renewal bands.\n\nClick a unit slot or roster entry to select that exact unit. The selected slot has a gold frame. M or right-click enters movement planning: green tiles are valid this generation, a thick line previews the route, and red means the pointed tile is unavailable. Established hunter groups automatically hunt any wild herd sharing their final tile; fishing targets are blue.\n\nEach unit can queue one order. A new order for that unit replaces its previous order; Backspace or the Cancel button removes it. Gold paths and Q badges are committed previews. Enter resolves every queued order simultaneously. Units without orders hold position; camp gathering is automatic.\n\nD dispatches hunters. A dispatched group appears at camp after resolution and can first receive orders next generation. R reintegrates hunters already at their source camp. When expeditions are enabled, P enters Prospect mode for hunters to survey nearby materials and ecology instead of hunting or fishing. Escape leaves targeting without changing queued orders.\n\nWheel zooms; middle-drag or arrows pan; C centers camp.\nHunter tethers preview the planned camp connection: green is supplied, amber crosses unknown terrain, and red will be disconnected. Hunters outside supply forage locally for subsistence before consuming carried provisions. Return to deposit surplus food. V switches tilesets. Hold still on a visible or remembered tile for two seconds for details. Saltwater is undrinkable. Wild herd labels are estimates: fewer than 10, rounded tens (~40), then broad hundreds (100+). Your own livestock counts are exact.";
            float contentHeight = text.CalcHeight(new GUIContent(helpText), width - 62);
            helpScroll = GUI.BeginScrollView(new Rect(r.x + 20, r.y + 62, width - 40, r.height - 120), helpScroll, new Rect(0, 0, width - 62, contentHeight));
            GUI.Label(new Rect(0, 0, width - 62, contentHeight), helpText, text);
            GUI.EndScrollView();
            if (Button(new Rect(r.x + 20, r.yMax - 45, width - 40, 32), "Return to the land")) help = false;
        }
        private static string Describe(Order order)
        {
            if (order.Kind == OrderKind.Dispatch) return "Dispatch " + order.Population + " people (spawns after resolution)";
            if (order.Kind == OrderKind.Hunt) return "Hunt herd " + order.Target + (order.Destination >= 0 ? " from tile " + order.Destination : "");
            if (order.Kind == OrderKind.Fish) return "Fish water tile " + order.Target + (order.Destination >= 0 ? " from tile " + order.Destination : " from current tile");
            if (order.Kind == OrderKind.Prospect) return "Prospect" + (order.Destination >= 0 ? " at tile " + order.Destination : " around current tile");
            if (order.Kind == OrderKind.Move) return "Move to tile " + order.Destination;
            if (order.Kind == OrderKind.Reintegrate) return "Reintegrate at source camp";
            if (order.Kind == OrderKind.Economy) return "Update settlement economy";
            if (order.Kind == OrderKind.FissionPolicy) return "Fission policy: " + (FissionPolicy)order.Target;
            if (order.Kind == OrderKind.ImmigrationPolicy) return "Immigration policy: " + (ImmigrationPolicy)order.Target;
            if (order.Kind == OrderKind.CivicFocus) return "Civic focus: " + (CivicFocus)order.Target;
            if (order.Kind == OrderKind.MartialFocus) return "Martial focus: " + (MartialFocus)order.Target;
            if (order.Kind == OrderKind.SecurityPosture) return "Security posture: " + (SecurityPosture)order.Target;
            if (order.Kind == OrderKind.LaunchRaid) return "Launch raid on camp " + order.Target;
            if (order.Kind == OrderKind.TributePosture) return "Tribute posture: " + (TributeResponsePosture)order.Target + (order.Population == 1 ? " (mutual consent)" : "");
            if (order.Kind == OrderKind.ProposeConfederacy) return "Propose Confederacy with camp " + order.Target + (order.Population == 1 ? " (crisis aid)" : "");
            if (order.Kind == OrderKind.ProposePatronage) return order.Population == 2
                ? "Request patronage from camp " + order.Target
                : "Offer patronage to camp " + order.Target + (order.Population == 1 ? " (+copper)" : "");
            if (order.Kind == OrderKind.DemandTribute) return "Demand " + (TributeForm)(order.Population / 3) + " tribute (tier " + (order.Population % 3) + ") from camp " + order.Target;
            if (order.Kind == OrderKind.RenegotiateOrSecede) return order.Population == 0
                ? "Secede / leave / release polity with camp " + order.Target
                : order.Population == 1
                    ? "Renegotiate / ease pact with camp " + order.Target
                    : "Enforce tribute on subordinate camp " + order.Target;
            if (order.Kind == OrderKind.IssueDirective) return order.Population == (int)SubordinateDirective.None
                ? "Clear directive on subordinate camp " + order.Target
                : "Issue " + (SubordinateDirective)order.Population + " directive to subordinate camp " + order.Target;
            if (order.Kind == OrderKind.AnnexOrSubjugate) return order.Population == (int)ConquestMode.PeacefulAnnex
                ? "Peacefully integrate subordinate camp " + order.Target
                : order.Population == (int)ConquestMode.ConquerAnnex
                    ? "Conquer and directly annex camp " + order.Target
                    : order.Population == (int)ConquestMode.ConquerNucleate
                        ? "Conquer and nucleate camp " + order.Target
                        : "Conquer and harshly subjugate camp " + order.Target;
            return "Hold position";
        }
        private static string TechName(Technology tech) => tech == Technology.AnimalHusbandry ? "Animal Husbandry" : tech == Technology.Cultivation ? "Agriculture / Cultivation" : "Watercraft";
        private bool Button(Rect rect, string label, bool accent = false) { var previous = GUI.backgroundColor; GUI.backgroundColor = accent ? new Color(.55f, .49f, .26f) : new Color(.32f, .37f, .32f); bool clicked = GUI.Button(rect, label, button); GUI.backgroundColor = previous; return clicked; }
        private static void Fill(Rect rect, Color color) { var before = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = before; }
        private static void Tint(Rect rect, Texture texture, Color color) { var before = GUI.color; GUI.color = color; GUI.DrawTexture(rect, texture); GUI.color = before; }
    }
}
