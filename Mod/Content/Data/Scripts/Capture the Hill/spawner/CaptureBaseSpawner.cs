using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Sandbox.Game.Entities;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner
{
    public static class CaptureBaseSpawner
    {
        public const double MinimumAtmosphereThicknessForBases = 2000;

        /// <summary>Nominal height of atmosphere bases as a fraction of the atmosphere thickness (requirement 0002).</summary>
        public const double NominalAtmosphereBaseFraction = 0.6;

        private sealed class PlannedBase
        {
            public CaptureBaseType Type;
            public double Radius;
        }

        /// <summary>
        /// Spawns the capture bases of every planet that has gravity and no capture bases yet. The number of bases
        /// per type is drawn from the configured range of the planet's size category.
        /// </summary>
        public static void CheckAndCreateBasesIfNeeded(
            List<CthPlanetInfo> planets,
            IDefinitionManagerProvider definitionManager,
            IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor,
            ModConfiguration configuration = null,
            Random random = null
        ) {
            if (planets == null || planets.Count == 0)
            {
                CthLogger.Info("Keine Planeten gefunden, Capture Base wird nicht erstellt.");
                return;
            }

            random = random ?? new Random();
            var settings = new PlanetSizeSettings(configuration ?? new ModConfiguration());
            foreach (var issue in settings.Issues)
            {
                CthLogger.Error($"Invalid capture base spawning setting {issue.Key}: {issue.Value}");
            }

            var existingBases = new List<CthEntity>();
            apiGateway.GetEntities(existingBases, e => e is MyCubeGrid && e.Name.Contains("-capture-base"));

            foreach (var planetInfo in planets)
            {
                if (planetInfo == null)
                {
                    continue;
                }

                try
                {
                    SpawnBasesForPlanet(planetInfo, existingBases, settings, definitionManager, apiGateway,
                        gameStateAccessor, random);
                }
                catch (Exception e)
                {
                    CthLogger.Error($"Failed to spawn capture bases for {planetInfo.Name}: {e}");
                }
            }
        }

        private static void SpawnBasesForPlanet(
            CthPlanetInfo planetInfo,
            List<CthEntity> existingBases,
            PlanetSizeSettings settings,
            IDefinitionManagerProvider definitionManager,
            IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor,
            Random random
        ) {
            if (float.IsNaN(planetInfo.Radius) || float.IsInfinity(planetInfo.Radius) || planetInfo.Radius <= 0)
            {
                CthLogger.Warning(
                    $"Cannot spawn capture bases for {planetInfo.Name}: planet radius {planetInfo.Radius} is invalid.");
                return;
            }

            CthLogger.Debug(
                $"Checking planet {planetInfo.Name} with radius {planetInfo.Radius / 1000} km for capture bases.");

            var hasBases = existingBases.Any(e => e.Name != null &&
                                                  e.Name.StartsWith(planetInfo.Name + "-capture-base-",
                                                      StringComparison.OrdinalIgnoreCase));
            if (hasBases)
            {
                CthLogger.Info($"{planetInfo.Name} already has capture bases.");
                return;
            }

            var planetCenter = planetInfo.PlanetPosition;
            var searchDirection = Vector3D.Up;
            var gravityBoundary = PositionTools.FindGravityBoundaryRadius(planetCenter, searchDirection,
                planetInfo.Radius, apiGateway);
            if (gravityBoundary < 0 && apiGateway.CalculateNaturalGravityAtPosition(
                    planetCenter + searchDirection * planetInfo.Radius) <= 0)
            {
                CthLogger.Info($"{planetInfo.Name} has no planetary gravity, no capture bases are spawned.");
                return;
            }

            var category = settings.GetCategory(planetInfo.Radius);
            var atmosphereThickness = planetInfo.AtmosphereRadius - planetInfo.Radius;
            var plannedBases = new List<PlannedBase>();
            var requestedCount = 0;

            var spaceCount = DrawCount(settings, category, CaptureBaseType.Space, random);
            requestedCount += spaceCount;
            if (spaceCount > 0 && gravityBoundary < 0)
            {
                CthLogger.Warning(
                    $"Could not determine the gravity boundary of {planetInfo.Name}; {spaceCount} space base(s) cannot be placed.");
            }
            else
            {
                for (var i = 0; i < spaceCount; i++)
                {
                    plannedBases.Add(new PlannedBase { Type = CaptureBaseType.Space, Radius = gravityBoundary });
                }
            }

            var atmosphereCount = atmosphereThickness >= MinimumAtmosphereThicknessForBases
                ? DrawCount(settings, category, CaptureBaseType.Atmosphere, random)
                : 0;
            requestedCount += atmosphereCount;
            var band = settings.GetAtmosphereBand(category);
            for (var i = 0; i < atmosphereCount; i++)
            {
                var fraction = band[0] + random.NextDouble() * (band[1] - band[0]);
                plannedBases.Add(new PlannedBase
                {
                    Type = CaptureBaseType.Atmosphere,
                    Radius = planetInfo.Radius + atmosphereThickness * fraction
                });
            }

            var groundCount = DrawCount(settings, category, CaptureBaseType.Ground, random);
            requestedCount += groundCount;
            for (var i = 0; i < groundCount; i++)
            {
                plannedBases.Add(new PlannedBase { Type = CaptureBaseType.Ground, Radius = planetInfo.Radius });
            }

            var positions = PositionTools.GenerateMaxMinDistancePoints(planetCenter,
                plannedBases.Select(b => b.Radius).ToList());

            var spawned = 0;
            var typeCounters = new Dictionary<CaptureBaseType, int>();
            for (var i = 0; i < plannedBases.Count; i++)
            {
                var plannedBase = plannedBases[i];
                var position = positions[i];
                var prefabSubtypeId = GetPrefabSubtypeId(plannedBase.Type);
                if (plannedBase.Type == CaptureBaseType.Ground)
                {
                    if (planetInfo.GetClosestPointOnSurface == null)
                    {
                        CthLogger.Error($"No surface information for {planetInfo.Name}, cannot place ground base.");
                        continue;
                    }

                    position = PositionTools.AdjustPositionForGroundContact(planetInfo, prefabSubtypeId, position,
                        definitionManager);
                }

                int index;
                typeCounters.TryGetValue(plannedBase.Type, out index);
                index++;
                if (CreateCaptureBase(planetInfo.Name, plannedBase.Type, index, position, planetCenter,
                        prefabSubtypeId, definitionManager, apiGateway, gameStateAccessor))
                {
                    typeCounters[plannedBase.Type] = index;
                    spawned++;
                    CthLogger.Info($"Created {plannedBase.Type} base {index} for {planetInfo.Name}");
                }
            }

            if (spawned < requestedCount)
            {
                CthLogger.Warning(
                    $"Placed only {spawned} of {requestedCount} capture bases for {planetInfo.Name}.");
            }
        }

        private static int DrawCount(
            PlanetSizeSettings settings,
            PlanetSizeCategory category,
            CaptureBaseType baseType,
            Random random
        ) {
            var range = settings.GetCountRange(category, baseType);
            return random.Next(range.Min, range.Max + 1);
        }

        private static string GetPrefabSubtypeId(
            CaptureBaseType baseType
        ) {
            switch (baseType)
            {
                case CaptureBaseType.Ground:
                    return "cth-capture-base-ground";
                case CaptureBaseType.Atmosphere:
                    return "cth-capture-base-atmo";
                default:
                    return "cth-capture-base-space";
            }
        }

        private static bool CreateCaptureBase(
            string planetName,
            CaptureBaseType baseType,
            int index,
            Vector3D position,
            Vector3D planetCenter,
            string prefabSubtypeId,
            IDefinitionManagerProvider manager,
            IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor
        ) {
            if (string.IsNullOrEmpty(planetName) || position.IsZero() || !position.IsValid())
            {
                CthLogger.Error($"Invalid parameters for creating capture base on [{planetName}] at {position}.");
                return false;
            }

            try
            {
                var captureBasePrefab = manager.GetPrefabDefinition(prefabSubtypeId);
                if (captureBasePrefab == null || captureBasePrefab.CubeGrids == null ||
                    captureBasePrefab.CubeGrids.Count == 0)
                {
                    CthLogger.Error(
                        $"Could not find prefab definition for {prefabSubtypeId}, cannot create capture base.");
                    return false;
                }

                var orientation = PositionTools.GetSurfaceOrientation(position, planetCenter);
                var spawnedGrids = new List<CthCubeGrid>();
                apiGateway.SpawnPrefab(
                    spawnedGrids,
                    prefabSubtypeId,
                    position,
                    orientation,
                    () => { HandleBaseSpawned(planetName, baseType, index, position, spawnedGrids, gameStateAccessor); }
                );
                return true;
            }
            catch (Exception e)
            {
                CthLogger.Error($"Failed to spawn {baseType} base {index} on {planetName}: {e}");
                return false;
            }
        }

        private static void HandleBaseSpawned(
            string planetName,
            CaptureBaseType baseType,
            int index,
            Vector3D position,
            List<CthCubeGrid> spawnedGrids,
            IGameStateAccessorProvider gameStateAccessor
        ) {
            foreach (var spawnedGrid in spawnedGrids)
            {
                spawnedGrid.SetName($"{planetName}-capture-base-{baseType}-{index}");
                spawnedGrid.SetDisplayName($"{planetName} Capture Base ({baseType} {index})");

                var baseData = new CaptureBaseData(
                    planetName,
                    spawnedGrid.Name,
                    spawnedGrid.DisplayName,
                    spawnedGrid.DisplayName,
                    baseType,
                    position
                );
                gameStateAccessor.AddBaseToPlanet(baseData);

                spawnedGrid.SetDestructibleBlocks(false);
                spawnedGrid.SetEditable(false);
                spawnedGrid.SetSave(true);

                CthLogger.Debug(
                    $"Handling spawn of capture base {spawnedGrid.Name} of type {baseType} on {planetName}.");
            }
        }
    }
}