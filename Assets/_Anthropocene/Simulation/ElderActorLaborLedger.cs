using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    internal sealed class ElderActorLaborPlan
    {
        internal ElderActorLaborCatalog Catalog;
        internal ElderActorLaborAttempt Attempt;
        internal EconomicIntent Intent;
        internal ProductionOrder Production;
        internal bool Executable => Attempt?.Valid == true && Intent != null && Production != null;
    }

    // Only syntax, masks and hard action constraints reject. A material-starved
    // specialist is a legal staffing choice whose unused capacity is an outcome.
    internal static class ElderActorLaborLedger
    {
        private const double Epsilon = 1e-8;

        internal static ElderActorLaborAttempt ValidateSyntax(ElderActorLaborCatalog catalog,
            ElderDirective directive)
        {
            var attempt = new ElderActorLaborAttempt { CampId = catalog?.CampId ?? -1,
                RemainingProposals = 1, CatalogDigest = catalog?.Digest };
            var violations = new List<ElderActorLaborViolation>();
            if (catalog == null)
            {
                var server = Violation("catalog-unavailable", 1, 0, "catalog",
                    Array.Empty<int>(), Array.Empty<int>());
                server.Knowledge = "server"; server.Avoidable = false;
                violations.Add(server);
                return Finish(attempt, violations);
            }
            if (directive == null || directive.SchemaVersion != ElderActorLaborContract.ActionSchemaVersion)
            {
                violations.Add(Violation("unsupported-action-schema", directive?.SchemaVersion ?? -1,
                    ElderActorLaborContract.ActionSchemaVersion, "schema", Array.Empty<int>(), Array.Empty<int>()));
                return Finish(attempt, violations);
            }
            var specialty = directive.LaborSpecialtyAllocation;
            if (specialty == null || specialty.Length != ElderActorLaborContract.SpecialtyRows)
            {
                violations.Add(Violation("specialty-row-count", specialty?.Length ?? -1,
                    ElderActorLaborContract.SpecialtyRows, "rows", Array.Empty<int>(), Array.Empty<int>()));
                return Finish(attempt, violations);
            }
            attempt.RequestedSpecialtyAllocation = (double[])specialty.Clone();
            ValidateSimplex(specialty, catalog.SpecialtyMask, "specialty",
                Enumerable.Range(0, specialty.Length).ToArray(), Array.Empty<int>(), violations);
            var activities = directive.LaborActivityAllocation;
            if (activities == null || activities.Length != ElderActorLaborContract.RoleRows)
            {
                violations.Add(Violation("activity-specialty-row-count", activities?.Length ?? -1,
                    ElderActorLaborContract.RoleRows, "rows", Array.Empty<int>(), Array.Empty<int>()));
                return Finish(attempt, violations);
            }
            for (int role = 0; role < ElderActorLaborContract.RoleRows; role++)
            {
                var row = activities[role];
                if (row == null || row.Length != ElderActorLaborContract.ActivityRows)
                {
                    violations.Add(Violation("activity-row-count", row?.Length ?? -1,
                        ElderActorLaborContract.ActivityRows, "rows", new[] { role + 1 }, Array.Empty<int>()));
                    continue;
                }
                attempt.RequestedActivityAllocation[role] = (double[])row.Clone();
                ValidateSimplex(row, catalog.ActivityMask[role], "activity", new[] { role + 1 },
                    Enumerable.Range(0, ElderActorLaborContract.ActivityRows)
                        .Select(activity => ElderActorLaborContract.FlatActivity(role, activity)).ToArray(), violations);
            }
            attempt = Finish(attempt, violations);
            if (attempt.Valid) PopulateAccepted(catalog, attempt, directive);
            return attempt;
        }

        internal static ElderActorLaborAttempt ValidateDecision(
            ElderActorLaborCatalog catalog, ElderDirective directive,
            ElderObservation observation, bool movementEnabled)
        {
            var attempt = ValidateSyntax(catalog, directive);
            var violations = attempt.Violations.Select(item => item.Copy()).ToList();
            if (directive == null ||
                directive.SchemaVersion != ElderActorLaborContract.ActionSchemaVersion)
                return Finish(attempt, violations);

            bool retiredNeutral = Math.Abs(directive.RetainedFieldOperation - 1) <= Epsilon &&
                Math.Abs(directive.RetainedHerdFraction - 1) <= Epsilon &&
                Math.Abs(directive.DevelopmentBudget) <= Epsilon &&
                Math.Abs(directive.FieldDevelopmentShare - .5) <= Epsilon &&
                Math.Abs(directive.FishingDevelopmentShare) <= Epsilon &&
                directive.ServiceLevels == null && directive.ClothingRoute == -1 &&
                directive.ShelterRoute == -1 && directive.CommitTurns == 1;
            if (!retiredNeutral)
                violations.Add(Violation("unsupported-action-schema", 1, 0,
                    "retired-controls-must-be-omitted", Array.Empty<int>(),
                    Array.Empty<int>()));

            int movement = directive.MovementCandidate;
            bool movementValid = movement != ElderModel9Contract.NativeMovement &&
                (movementEnabled || movement == -1) && observation?.Mask != null &&
                observation.Mask.AllowsMovement(movement);
            if (!movementValid)
                violations.Add(Violation("unsupported-action-schema", movement,
                    -1, "movement-code", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.FissionPolicy < 0 || directive.FissionPolicy > 2)
                violations.Add(Violation("unsupported-action-schema",
                    directive.FissionPolicy, 2, "fission-policy",
                    Array.Empty<int>(), Array.Empty<int>()));

            bool tradeValid = directive.TradeValue?.Length == ElderTrade.Groups.Length &&
                directive.TradeGate?.Length == ElderTrade.Groups.Length &&
                ElderRLContract.Finite(directive.TradeExportShare) &&
                directive.TradeExportShare >= 0 && directive.TradeExportShare <= 1;
            if (tradeValid)
                for (int group = 0; group < ElderTrade.Groups.Length; group++)
                    tradeValid &= ElderRLContract.Finite(directive.TradeValue[group]) &&
                        directive.TradeValue[group] >= ElderTrade.MinValue &&
                        directive.TradeValue[group] <= ElderTrade.MaxValue &&
                        directive.TradeGate[group] >= 0 && directive.TradeGate[group] <= 2;
            if (!tradeValid)
                violations.Add(Violation("unsupported-action-schema", 1, 0,
                    "trade-posture", Array.Empty<int>(), Array.Empty<int>()));

            // Contract 14 Layer B & C range validation (absent / -1 remains valid for legacy callers).
            if (directive.ImmigrationPolicy < -1 || directive.ImmigrationPolicy > 2)
                violations.Add(Violation("unsupported-action-schema", directive.ImmigrationPolicy, 2,
                    "immigration-policy", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.CivicFocus < -1 || directive.CivicFocus > 2)
                violations.Add(Violation("unsupported-action-schema", directive.CivicFocus, 2,
                    "civic-focus", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.SubsistencePolicySpecified &&
                (directive.SubsistenceAutomatic ||
                 !ElderRLContract.Finite(directive.SubsistenceFishHomePercent) || directive.SubsistenceFishHomePercent < 0 || directive.SubsistenceFishHomePercent > 100 ||
                 !ElderRLContract.Finite(directive.SubsistencePastureHomePercent) || directive.SubsistencePastureHomePercent < 0 || directive.SubsistencePastureHomePercent > 100))
                violations.Add(Violation("unsupported-action-schema", 1, 0,
                    "subsistence-policy", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.PastureMode < -1 || directive.PastureMode > 2 ||
                !ElderRLContract.Finite(directive.PastureAwayPercent) || directive.PastureAwayPercent < 0 || directive.PastureAwayPercent > 80 ||
                !ElderRLContract.Finite(directive.PastureMaxPrice) || directive.PastureMaxPrice < 0)
                violations.Add(Violation("unsupported-action-schema", directive.PastureMode, 2,
                    "pasture-policy", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.LivestockPolicySpecified &&
                (directive.LivestockAutomatic ||
                 directive.LivestockTargetAnimals < 0 || directive.LivestockTargetAnimals > 1000000 ||
                 !ElderRLContract.Finite(directive.LivestockMaxSalePercent) || directive.LivestockMaxSalePercent < 0 || directive.LivestockMaxSalePercent > 100 ||
                 !ElderRLContract.Finite(directive.LivestockMinPrice) || directive.LivestockMinPrice < 0 ||
                 !ElderRLContract.Finite(directive.LivestockMaxPrice) || directive.LivestockMaxPrice < directive.LivestockMinPrice ||
                 !ElderRLContract.Finite(directive.LivestockSavingsFraction) || directive.LivestockSavingsFraction < 0 || directive.LivestockSavingsFraction > 1))
                violations.Add(Violation("unsupported-action-schema", 1, 0,
                    "livestock-policy", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.ExpeditionMode < -1 || directive.ExpeditionMode > 2 ||
                !ElderRLContract.Finite(directive.ExpeditionMaxCrewPercent) || directive.ExpeditionMaxCrewPercent < 0 || directive.ExpeditionMaxCrewPercent > 100)
                violations.Add(Violation("unsupported-action-schema", directive.ExpeditionMode, 2,
                    "expedition-policy", Array.Empty<int>(), Array.Empty<int>()));
            if (directive.WeirTargetRow < -1 || directive.IrrigationTargetRow < -1 ||
                !ElderRLContract.Finite(directive.ProtectedClothingFraction) ||
                (directive.ProtectedClothingFraction >= 0 && directive.ProtectedClothingFraction > 1))
                violations.Add(Violation("unsupported-action-schema", 1, 0,
                    "layer-c-targets", Array.Empty<int>(), Array.Empty<int>()));

            return Finish(attempt, violations);
        }

        internal static ElderActorLaborPlan Evaluate(ElderCompilationContext context,
            ElderDirective directive)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var world = context.World;
            var camp = context.CommittedCamp;
            // Syntax and masks are bound to the committed decision observation.
            var originAccess = FishingEconomy.BuildAccess(world, camp, camp.Tile, camp.Population,
                world.Days, world.Config.TurnDays);
            int scoutPop = HeuristicTribePolicy.PreviewScoutDispatchPopulation(world, camp);
            var catalog = ElderActorLaborCompiler.BuildCatalog(world, camp, originAccess,
                scoutDispatchPopulation: scoutPop);
            var attempt = ValidateSyntax(catalog, directive);
            var result = new ElderActorLaborPlan { Catalog = catalog, Attempt = attempt };
            if (!attempt.Valid) return result;

            // Q4: when AllowScouting is true and a scout dispatch is departing, PlanningCamp.Population
            // already reflects the remaining resident headcount when ExpeditionEconomy is active.
            int effectivePop = Math.Max(0, context.PlanningCamp.Population);
            if (effectivePop != attempt.AcceptedSpecialtyResidents.Sum())
                attempt.AcceptedSpecialtyResidents = Apportion(attempt.RequestedSpecialtyAllocation, effectivePop);

            double years = catalog.TurnYears;
            var roleCounts = new int[ElderActorLaborContract.RoleRows];
            int activityCols = 4 + ElderActorLaborContract.GoodsRows;
            var intent = new EconomicIntent { AutomationTurns = 0,
                Labor = new EconomicLaborPlan { PolicyAuthority = true, ActorActivityAuthority = true,
                    ActorActivityWorkers = Enumerable.Range(0, ElderActorLaborContract.RoleRows)
                        .Select(_ => new double[activityCols]).ToArray() } };
            double Workers(int role, int activity) =>
                attempt.AcceptedSpecialtyResidents[role + 1] *
                attempt.RequestedActivityAllocation[role][activity];
            for (int role = 0; role < ElderActorLaborContract.RoleRows; role++)
            {
                int count = attempt.AcceptedSpecialtyResidents[role + 1]; roleCounts[role] = count;
                if (count > 0) intent.Assignments.Add(new PopulationAssignment
                    { Role = WorkforceRoles.All[role], Population = count });
                var target = new double[activityCols];
                target[0] = attempt.RequestedActivityAllocation[role][1];
                target[1] = attempt.RequestedActivityAllocation[role][2];
                target[2] = attempt.RequestedActivityAllocation[role][3];
                target[3] = attempt.RequestedActivityAllocation[role][4];
                for (int good = 0; good < ElderActorLaborContract.GoodsRows; good++)
                    target[4 + good] = attempt.RequestedActivityAllocation[role][11 + good];
                intent.Labor.ActorActivityWorkers[role] = target.Select(value => Math.Max(0, value) * count).ToArray();
            }
            int gatherer = Array.IndexOf(WorkforceRoles.All, WorkforceRoles.Gatherer),
                farmer = Array.IndexOf(WorkforceRoles.All, WorkforceRoles.Farmer),
                herder = Array.IndexOf(WorkforceRoles.All, WorkforceRoles.Herder),
                fisher = Array.IndexOf(WorkforceRoles.All, WorkforceRoles.Fisher);
            intent.Labor.ActorIdleWorkers = attempt.AcceptedSpecialtyResidents[0];
            intent.Labor.ActorFoodGathererWorkers = Workers(gatherer, 1);
            intent.Labor.MaterialGatherers = Workers(gatherer, 2) + Workers(gatherer, 3) + Workers(gatherer, 4);
            intent.Labor.ActorFieldOperationWorkers = Workers(farmer, 5);
            intent.Labor.ActorFieldExpansionWorkers = Workers(farmer, 6);
            intent.Labor.ExpansionFarmers = intent.Labor.ActorFieldExpansionWorkers;
            intent.Labor.ActorHerdManagementWorkers = Workers(herder, 7);
            intent.Labor.ActorHerdExpansionWorkers = Workers(herder, 8);
            int acceptedHerders = attempt.AcceptedSpecialtyResidents[herder + 1];
            intent.ManagedBreedingIntensity = acceptedHerders > 0
                ? Numbers.Clamp(intent.Labor.ActorHerdExpansionWorkers / acceptedHerders, 0, 1) : 0;
            intent.Labor.ActorFishingHarvestWorkers = Workers(fisher, 9);
            intent.Labor.ActorFishingDevelopmentWorkers = Workers(fisher, 10);

            // Layer B policy compilation onto EconomicIntent (Q5: explicit Automatic = false for Subsistence & Livestock).
            CompileLayerBPolicies(world, camp, directive, intent);

            // Layer C ProductionOrder compilation (all 20 CraftGoods + infrastructure grants + ProtectedClothingUnits).
            var production = ProductionOrder.FromActorLabor(intent.Labor.ActorActivityWorkers);
            CompileLayerCInfrastructure(world, camp, originAccess, directive, intent, production, years);

            result.Intent = intent;
            result.Production = production;
            return result;
        }

        private static void CompileLayerBPolicies(WorldState world, Camp camp, ElderDirective directive, EconomicIntent intent)
        {
            if (directive.SubsistencePolicySpecified && SubsistenceClaims.Enabled(world))
            {
                intent.Subsistence = new SubsistencePolicy
                {
                    Automatic = false,
                    FishHomePercent = (int)Math.Round(Numbers.Clamp(directive.SubsistenceFishHomePercent, 0, 100)),
                    PastureHomePercent = (int)Math.Round(Numbers.Clamp(directive.SubsistencePastureHomePercent, 0, 100)),
                    OveruseFish = directive.SubsistenceOveruseFish,
                    OverusePasture = directive.SubsistenceOverusePasture
                };
            }
            if (directive.PastureMode >= 0 && PastureEconomy.Enabled(world))
            {
                var mode = (PastureMode)Math.Max(0, Math.Min(2, directive.PastureMode));
                int destTile = -1;
                if (mode == PastureMode.Destination && directive.PastureDestinationRow >= 0)
                {
                    var index = new PlanningIndex(world);
                    var obs = new AgentObservationBuilder().Build(world, camp.Player, index, false, true);
                    var own = obs.Settlements.FirstOrDefault(s => s.Id == camp.Id);
                    var tiles = own != null ? PastureEconomy.KnownDestinations(obs, own).Take(8).ToArray() : Array.Empty<int>();
                    if (directive.PastureDestinationRow < tiles.Length)
                        destTile = tiles[directive.PastureDestinationRow];
                    else
                        mode = PastureMode.Home;
                }
                intent.Pasture = new PasturePolicy
                {
                    Mode = mode,
                    Destination = destTile,
                    AwayPercent = (int)Math.Round(Numbers.Clamp(directive.PastureAwayPercent, 0, 80)),
                    AcceptPaidAccess = mode != PastureMode.Home && directive.PastureAcceptPaid,
                    MaximumFoodPerForage = Math.Max(0, directive.PastureMaxPrice)
                };
            }
            if (directive.LivestockPolicySpecified && LivestockEconomy.Enabled(world))
            {
                string species = directive.LivestockSpecies;
                if (string.IsNullOrEmpty(species) || !world.Config.Species.Any(s => s.Id == species))
                {
                    int idx = Math.Max(0, Math.Min(ElderActorLaborContract.LivestockSpeciesIds.Length - 1, directive.LivestockSpeciesIndex));
                    species = ElderActorLaborContract.LivestockSpeciesIds[idx];
                    if (!world.Config.Species.Any(s => s.Id == species)) species = "cattle";
                }
                double minPrice = Math.Max(0, directive.LivestockMinPrice);
                double maxPrice = Math.Max(minPrice, directive.LivestockMaxPrice);
                intent.Livestock = new LivestockPolicy
                {
                    Automatic = false,
                    Buy = directive.LivestockBuy,
                    Sell = directive.LivestockSell,
                    UseTraction = directive.LivestockUseTraction,
                    Species = species,
                    TargetAnimals = Math.Max(0, Math.Min(1000000, directive.LivestockTargetAnimals)),
                    MaximumSalePercent = (int)Math.Round(Numbers.Clamp(directive.LivestockMaxSalePercent, 0, 100)),
                    MinimumFoodPerAnimal = minPrice,
                    MaximumFoodPerAnimal = maxPrice,
                    SavingsFraction = Numbers.Clamp(directive.LivestockSavingsFraction, 0, 1)
                };
            }
            if (directive.ExpeditionMode >= 0 && ExpeditionEconomy.Enabled(world))
            {
                var mode = (ExpeditionMode)Math.Max(0, Math.Min(2, directive.ExpeditionMode));
                int targetTile = -1;
                MaterialId targetMat = MaterialId.Stone;
                if (mode == ExpeditionMode.Target && directive.ExpeditionSiteRow >= 0)
                {
                    var index = new PlanningIndex(world);
                    var sites = ExpeditionEconomy.LegalSites(world, camp, index).Take(12).ToArray();
                    if (directive.ExpeditionSiteRow < sites.Length && sites[directive.ExpeditionSiteRow] != null)
                    {
                        targetTile = sites[directive.ExpeditionSiteRow].Tile;
                        targetMat = sites[directive.ExpeditionSiteRow].Material;
                    }
                    else
                        mode = ExpeditionMode.Off;
                }
                int maxCap = ExpeditionEconomy.MaxCrewPercent(world);
                intent.Expedition = new ExpeditionPolicy
                {
                    Mode = mode,
                    TargetTile = targetTile,
                    TargetMaterial = targetMat,
                    MaxCrewPercent = Math.Max(0, Math.Min(maxCap, (int)Math.Round(Numbers.Clamp(directive.ExpeditionMaxCrewPercent, 0, maxCap)))),
                    AllowScouting = directive.AllowScouting
                };
            }
        }

        private static void CompileLayerCInfrastructure(WorldState world, Camp camp, FishingAccessPlan originAccess,
            ElderDirective directive, EconomicIntent intent, ProductionOrder production, double years)
        {
            var recipes = NeolithicProduction.Recipes(world.Config).ToDictionary(r => r.Good);
            double AnnualRate(CraftGood good, string role)
                => recipes.TryGetValue(good, out var recipe)
                    ? SpecialistProductivity.CraftRate(world, camp, recipe, role) * world.Config.DaysPerYear / world.Config.BaseDays
                    : 0;
            double PlannedUnits(CraftGood good)
            {
                double total = 0;
                int col = 4 + (int)good;
                for (int r = 0; r < ElderActorLaborContract.RoleRows; r++)
                {
                    double workers = intent.Labor.ActorActivityWorkers[r][col];
                    if (workers > 1e-12) total += workers * years * AnnualRate(good, WorkforceRoles.All[r]);
                }
                return Math.Max(0, total);
            }

            if (IrrigationEconomy.Enabled(world))
            {
                double buildUnits = PlannedUnits(CraftGood.CanalConstruction);
                double upkeepUnits = PlannedUnits(CraftGood.CanalMaintenance);
                IrrigationProject project = null;
                if (buildUnits > 1e-12)
                {
                    var cands = IrrigationEconomy.ObserveOpportunities(world, camp);
                    IrrigationCandidateObservation chosen = null;
                    if (directive.IrrigationTargetRow >= 0 && directive.IrrigationTargetRow < cands.Length)
                        chosen = cands[directive.IrrigationTargetRow];
                    else if (cands.Length > 0)
                        chosen = cands[0];
                    if (chosen != null)
                    {
                        project = new IrrigationProject
                        {
                            Source = chosen.Source,
                            Target = chosen.Target,
                            Route = chosen.Route == null ? Array.Empty<int>() : (int[])chosen.Route.Clone(),
                            Remaining = chosen.Remaining
                        };
                        buildUnits = Math.Min(buildUnits, Math.Max(0, chosen.Remaining));
                    }
                    else buildUnits = 0;
                }
                if (upkeepUnits > 1e-12)
                    upkeepUnits = Math.Min(upkeepUnits, Math.Max(0, IrrigationEconomy.UpkeepDemand(world, camp, years)));
                if (buildUnits > 1e-12 || upkeepUnits > 1e-12)
                    production.Irrigation = new IrrigationOrder { Project = project, Construction = buildUnits, Upkeep = upkeepUnits };
            }
            if (CivicGovernance.CivicRecipesAvailable(world, camp))
            {
                double build = PlannedUnits(CraftGood.CivicConstruction);
                double upkeep = PlannedUnits(CraftGood.CivicMaintenance);
                if (build > 1e-12 || upkeep > 1e-12)
                    production.Civic = new CivicOrder { Construction = build, Upkeep = upkeep };
            }
            if (CivicGovernance.SanitationRecipesAvailable(world, camp))
            {
                double build = PlannedUnits(CraftGood.SanitationConstruction);
                double upkeep = PlannedUnits(CraftGood.SanitationMaintenance);
                if (build > 1e-12 || upkeep > 1e-12)
                    production.Sanitation = new CivicOrder { Construction = build, Upkeep = upkeep };
            }
            if (KilnEconomy.Enabled(world, camp))
            {
                double kilnBuild = PlannedUnits(CraftGood.KilnConstruction);
                if (kilnBuild > 1e-12) production.KilnConstruction = kilnBuild;
            }
            if (WeirEconomy.Enabled(world, camp))
            {
                double weirBuild = PlannedUnits(CraftGood.WeirConstruction);
                int weirTile = -1;
                if (weirBuild > 1e-12 && originAccess?.Grounds != null && originAccess.Grounds.Length > 0)
                {
                    if (directive.WeirTargetRow >= 0 && directive.WeirTargetRow < originAccess.Grounds.Length &&
                        WeirEconomy.Suitable(world, originAccess.Grounds[directive.WeirTargetRow].TileId))
                        weirTile = originAccess.Grounds[directive.WeirTargetRow].TileId;
                    else
                    {
                        var firstSuitable = originAccess.Grounds.FirstOrDefault(g => WeirEconomy.Suitable(world, g.TileId));
                        if (firstSuitable != null) weirTile = firstSuitable.TileId;
                    }
                }
                if (weirBuild > 1e-12 && weirTile >= 0)
                {
                    production.WeirConstruction = weirBuild;
                    production.WeirTile = weirTile;
                }
            }
            if (directive.ProtectedClothingFraction >= 0)
            {
                double need = ProtectedClothingEnvelope(world, camp, years);
                production.ProtectedClothingUnits = Numbers.Clamp(directive.ProtectedClothingFraction, 0, 1) * Math.Max(0, need);
            }
        }

        internal static double ProtectedClothingEnvelope(WorldState world, Camp camp, double years)
        {
            double clothStock = Math.Max(0, camp.Inventory.Cloth - camp.TradeExport(CraftGood.Cloth));
            double fabricStock = Math.Max(0, camp.Inventory.AnimalFabric - camp.TradeExport(CraftGood.AnimalFabric));
            double need = NeolithicProduction.ClothingNeedUnits(world.Config.Neolithic, camp.Population, years, clothStock, fabricStock);
            if (PhysicalDemography.Enabled(world.Config))
            {
                double fertilityFactor = PhysicalDemography.FertilityFactor(world, camp);
                double linked = camp.Population + world.Hunters.Where(h => h.SourceCamp == camp.Id && Supply.Connected(world, h)).Sum(h => h.Population);
                double effective = Math.Max(0, linked + camp.GrowthRemainder - camp.DeathRemainder);
                double maxYears = PhysicalDemography.BirthOnlyPersonYears(effective, world.Config.BaseBirthRate * fertilityFactor, years);
                double birthNeed = Math.Max(0, PhysicalDemography.ClothingPerPersonYear(world.Config) * maxYears - clothStock - fabricStock);
                if (birthNeed > need) need = birthNeed;
            }
            return need;
        }

        // Largest-remainder apportionment with stable ordinal tie-breaking (identical to Python r6_action_codec).
        public static int[] Apportion(double[] shares, int residents)
        {
            if (residents < 0 || shares == null || shares.Length == 0 || shares.Any(x => !ElderRLContract.Finite(x) || x < 0) || Math.Abs(shares.Sum() - 1) > 1e-8)
                throw new ArgumentException("Invalid apportionment.");
            double sum = shares.Sum();
            var exact = shares.Select(x => x / sum * residents).ToArray();
            var counts = exact.Select(x => (int)Math.Floor(x)).ToArray();
            foreach (int i in Enumerable.Range(0, shares.Length).OrderByDescending(i => exact[i] - counts[i]).ThenBy(i => i).Take(residents - counts.Sum())) counts[i]++;
            return counts;
        }

        private static void PopulateAccepted(ElderActorLaborCatalog catalog,
            ElderActorLaborAttempt attempt, ElderDirective directive)
        {
            int scoutSub = directive != null && directive.AllowScouting ? Math.Max(0, catalog.ScoutDispatchPopulation) : 0;
            int population = Math.Max(0, catalog.Population - scoutSub);
            double years = catalog.TurnYears;
            for (int specialty = 0;
                specialty < ElderActorLaborContract.SpecialtyRows; specialty++)
                attempt.RequestedSpecialtyResidents[specialty] =
                    attempt.RequestedSpecialtyAllocation[specialty] * population;
            attempt.AcceptedSpecialtyResidents = Apportion(
                attempt.RequestedSpecialtyAllocation, population);
            for (int role = 0; role < ElderActorLaborContract.RoleRows; role++)
                for (int activity = 0;
                    activity < ElderActorLaborContract.ActivityRows; activity++)
                {
                    double share = attempt.RequestedActivityAllocation[role][activity];
                    attempt.RequestedActivityWorkerYears[role][activity] =
                        attempt.RequestedSpecialtyResidents[role + 1] * years * share;
                    attempt.PlannedActivityWorkerYears[role][activity] =
                        attempt.AcceptedSpecialtyResidents[role + 1] * years * share;
                }
        }

        private static void ValidateSimplex(double[] values, bool[] mask, string prefix,
            int[] specialties, int[] activities, List<ElderActorLaborViolation> violations)
        {
            for (int index = 0; index < values.Length; index++)
            {
                double value = values[index];
                string reason = !ElderRLContract.Finite(value) ? prefix + "-nonfinite" :
                    value < 0 ? prefix + "-negative" :
                    !mask[index] && Math.Abs(value) > Epsilon ? prefix + "-masked-nonzero" : null;
                if (reason != null) violations.Add(Violation(reason, value, 0, "share", specialties,
                    activities.Length == values.Length ? new[] { activities[index] } : activities));
            }
            double sum = values.Where(ElderRLContract.Finite).Sum();
            double expected = mask.Any(value => value) ? 1 : 0;
            if (Math.Abs(sum - expected) > Epsilon)
                violations.Add(Violation(prefix + "-sum", sum, expected, "share", specialties, activities));
        }
        private static ElderActorLaborAttempt Finish(ElderActorLaborAttempt attempt,
            List<ElderActorLaborViolation> violations)
        {
            attempt.Violations = violations.ToArray(); attempt.Valid = violations.Count == 0;
            var avoidable = violations.Where(item => item.Avoidable == true &&
                item.Knowledge == "actor-visible").ToArray();
            attempt.FeasibilityCost = avoidable.Length == 0 ? 0 : 1 + avoidable
                .Sum(item => Math.Max(0, Math.Min(1, item.Severity)));
            if (attempt.FeasibilityCost > ElderActorLaborContract.FeasibilityCostMaximum + 1e-9)
                throw new InvalidOperationException(
                    "Actor-labor feasibility cost exceeded its producer bound.");
            return attempt;
        }
        private static ElderActorLaborViolation Violation(string reason, double requested,
            double available, string unit, int[] specialties, int[] activities)
        {
            bool requestedKnown = ElderRLContract.Finite(requested),
                availableKnown = ElderRLContract.Finite(available);
            return new ElderActorLaborViolation { ReasonCode = ElderActorLaborContract.ReasonCode(reason),
                Reason = reason, Knowledge = "actor-visible", Unit = unit, Phase = "decision",
                SpecialtyRows = specialties, ActivityRows = activities,
                Requested = requestedKnown ? requested : 0,
                Available = availableKnown ? available : 0,
                RequestedKnown = requestedKnown, AvailableKnown = availableKnown,
                Avoidable = true, Severity = requestedKnown && availableKnown
                    ? Math.Min(1, Math.Abs(requested - available) /
                        Math.Max(1e-12, Math.Abs(available))) : 1 };
        }
    }
}
