using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Entities;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner
{
    public static class CaptureBaseSpawner
    {
        public static void CheckAndCreateBasesIfNeeded(List<CthPlanetInfo> planets,
            IDefinitionManagerProvider definitionManager, IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor)
        {
            if (planets == null || planets.Count == 0)
            {
                CthLogger.Info("Keine Planeten gefunden, Capture Base wird nicht erstellt.");
                return;
            }

            var existingBases = new List<CthEntity>();
            apiGateway.GetEntities(existingBases, e => e is MyCubeGrid && e.Name.Contains("-capture-base"));

            foreach (var planetInfo in planets)
            {
                CthLogger.Debug(
                    $"Checking planet {planetInfo.Name} with radius {planetInfo.Radius / 1000} km for capture bases.");

                var basesOfPlanet = existingBases.Where(e => e.Name.ToLower().StartsWith(planetInfo.Name.ToLower()))
                    .ToList();
                var basesOfPlanetCount = basesOfPlanet.Count();
                var expectedPlanetBaseCount = GetExpectedPlanetBaseCount(planetInfo.Radius / 1000);

                if (basesOfPlanetCount == expectedPlanetBaseCount || basesOfPlanetCount > expectedPlanetBaseCount)
                {
                    CthLogger.Info(
                        $"{planetInfo.Name} has {basesOfPlanetCount} bases, expected {expectedPlanetBaseCount}, no new base needed.");
                    continue;
                }

                var existingPlanetBasePositions = basesOfPlanet
                    .Select(e => e.Position)
                    .ToList();
                var planetBasePositionOnGround = PositionTools.GenerateMaxDistanceSurfacePoints(
                    planetInfo.PlanetPosition,
                    planetInfo.Radius, existingPlanetBasePositions, expectedPlanetBaseCount);

                var planetCenter = planetInfo.PlanetPosition;

                if (expectedPlanetBaseCount >= 1 && !basesOfPlanet.Any(e => e.Name.EndsWith("ground")))
                {
                    if (planetBasePositionOnGround.Count > 0)
                    {
                        var groundBasePosition = planetBasePositionOnGround.Pop();
                        groundBasePosition =
                            PositionTools.AdjustPositionForGroundContact(planetInfo, "cth-capture-base-ground",
                                groundBasePosition, definitionManager);
                        CreateCaptureBase(planetInfo.Name, CaptureBaseType.Ground, groundBasePosition,
                            planetCenter, "cth-capture-base-ground", definitionManager, apiGateway, gameStateAccessor);
                        CthLogger.Info("Created ground base for " + planetInfo.Name);
                    }
                    else
                    {
                        CthLogger.Error($"Found no position for Capture Base Ground on {planetInfo.Name}.");
                    }
                }

                if (expectedPlanetBaseCount >= 2 && !basesOfPlanet.Any(e => e.Name.EndsWith("atmosphere")))
                {
                    if (planetBasePositionOnGround.Count > 0)
                    {
                        var atmosphereBasePositionOnGround = planetBasePositionOnGround.Pop();
                        var planetGravity =
                            apiGateway.CalculateNaturalGravityAtPosition(atmosphereBasePositionOnGround) / 9.81f;
                        var atmosphereBasePosition =
                            PositionTools.FindCorrectHeightForPositionForDesiredGravity(atmosphereBasePositionOnGround,
                                planetCenter, planetGravity / 2, apiGateway);
                        CreateCaptureBase(planetInfo.Name, CaptureBaseType.Atmosphere, atmosphereBasePosition,
                            planetCenter, "cth-capture-base-atmo", definitionManager, apiGateway, gameStateAccessor);
                        CthLogger.Info("Created atmosphere base for " + planetInfo.Name);
                    }
                    else
                    {
                        CthLogger.Error($"Found no position for Capture Base Atmosphere on {planetInfo.Name}.");
                    }
                }

                if (expectedPlanetBaseCount == 3 && !basesOfPlanet.Any(e => e.Name.EndsWith("space")))
                {
                    if (planetBasePositionOnGround.Count > 0)
                    {
                        var spaceBasePositionOnGround = planetBasePositionOnGround.Pop();
                        var spaceBasePosition =
                            PositionTools.FindCorrectHeightForPositionForDesiredGravity(spaceBasePositionOnGround,
                                planetCenter, 0.0f, apiGateway);
                        var higherSpaceBasePosition = spaceBasePosition + Vector3D.Up * 1000;
                        CreateCaptureBase(planetInfo.Name, CaptureBaseType.Space, higherSpaceBasePosition,
                            planetCenter, "cth-capture-base-space", definitionManager, apiGateway, gameStateAccessor);
                        CthLogger.Info("Created space base for " + planetInfo.Name);
                    }
                    else
                    {
                        CthLogger.Error($"Found no position for Capture Base Space on {planetInfo.Name}.");
                    }
                }
            }
        }

        private static int GetExpectedPlanetBaseCount(float planetRadius)
        {
            if (planetRadius >= 60)
            {
                return 3;
            }

            return planetRadius >= 20 ? 2 : 1;
        }

        private static void CreateCaptureBase(
            string planetName, CaptureBaseType baseType, Vector3D position, Vector3D planetCenter,
            string prefabSubtypeId, IDefinitionManagerProvider manager, IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor)
        {
            if (string.IsNullOrEmpty(planetName) || position.IsZero())
            {
                CthLogger.Error($"Invalid parameters for creating capture base on [{planetName}] at {position}.");
                return;
            }

            var orientation = PositionTools.GetSurfaceOrientation(position, planetCenter);

            try
            {
                var captureBasePrefab = manager.GetPrefabDefinition(prefabSubtypeId);
                if (captureBasePrefab == null || captureBasePrefab.CubeGrids == null ||
                    captureBasePrefab.CubeGrids.Count == 0)
                {
                    CthLogger.Error(
                        $"Could not find prefab definition for {prefabSubtypeId}, cannot create capture base.");
                    return;
                }

                var spawnedGrids = new List<CthCubeGrid>();
                apiGateway.SpawnPrefab(
                    spawnedGrids,
                    prefabSubtypeId,
                    position,
                    orientation,
                    () => { HandleBaseSpawned(planetName, baseType, spawnedGrids, gameStateAccessor); }
                );
            }
            catch (Exception e)
            {
                CthLogger.Error(e.Message);
                CthLogger.Error(e.StackTrace);
                throw;
            }
        }

        private static void HandleBaseSpawned(string planetName, CaptureBaseType baseType,
            List<CthCubeGrid> spawnedGrids, IGameStateAccessorProvider gameStateAccessor)
        {
            foreach (var spawnedGrid in spawnedGrids)
            {
                spawnedGrid.SetName($"{planetName}-capture-base-{baseType}");
                spawnedGrid.SetDisplayName($"{planetName} Capture Base ({baseType})");

                gameStateAccessor.AddBaseToPlanet(new CaptureBaseData(
                    planetName,
                    spawnedGrid.Name,
                    spawnedGrid.DisplayName,
                    baseType
                ));

                spawnedGrid.SetDestructibleBlocks(false);
                spawnedGrid.SetEditable(false);
                spawnedGrid.SetSave(true);

                CreateSafeZoneAroundBaseGrid(spawnedGrid, baseType);

                CthLogger.Debug(
                    $"Handling spawn of capture base {spawnedGrid.Name} of type {baseType} on {planetName}.");
            }
        }

        private static void CreateSafeZoneAroundBaseGrid(CthCubeGrid baseGrid, CaptureBaseType baseType)
        {
            var safeZone = MySessionComponentSafeZones.CrateSafeZone(baseGrid.WorldMatrix,
                MySafeZoneShape.Sphere,
                MySafeZoneAccess.Blacklist, Array.Empty<long>(), Array.Empty<long>(),
                ConfigByTypeHelper.GetCaptureRadiusByBaseType(baseType), true, false,
                name: $"{baseGrid.Name}-safezone");
            MyEntities.Add(safeZone);
        }
    }
}