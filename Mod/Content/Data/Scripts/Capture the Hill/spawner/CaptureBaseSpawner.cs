using System;
using System.Collections.Generic;
using System.Linq;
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
        public static void CheckAndCreateBasesIfNeeded(
            List<CthPlanetInfo> planets,
            IDefinitionManagerProvider definitionManager,
            IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor
        ) {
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

                var basesOfPlanet = existingBases
                    .Where(e => e.Name != null &&
                                e.Name.StartsWith(planetInfo.Name + "-capture-base-",
                                    StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var requiredBaseTypes = GetRequiredBaseTypes(planetInfo.Radius / 1000);
                var missingBaseTypes = requiredBaseTypes
                    .Where(baseType => !basesOfPlanet.Any(e =>
                        e.Name.EndsWith("-capture-base-" + baseType, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                if (missingBaseTypes.Count == 0)
                {
                    CthLogger.Info($"{planetInfo.Name} has all required capture base types.");
                    continue;
                }

                var existingPlanetBasePositions = basesOfPlanet
                    .Select(e => e.Position)
                    .ToList();
                var planetBasePositionOnGround = PositionTools.GenerateMaxDistanceSurfacePoints(
                    planetInfo.PlanetPosition,
                    planetInfo.Radius, existingPlanetBasePositions,
                    existingPlanetBasePositions.Count + missingBaseTypes.Count);

                var planetCenter = planetInfo.PlanetPosition;

                foreach (var baseType in missingBaseTypes)
                {
                    if (planetBasePositionOnGround.Count > 0)
                    {
                        var basePosition = planetBasePositionOnGround.Pop();
                        string prefabSubtypeId;
                        switch (baseType)
                        {
                            case CaptureBaseType.Ground:
                                prefabSubtypeId = "cth-capture-base-ground";
                                basePosition = PositionTools.AdjustPositionForGroundContact(planetInfo,
                                    prefabSubtypeId, basePosition, definitionManager);
                                break;
                            case CaptureBaseType.Atmosphere:
                                prefabSubtypeId = "cth-capture-base-atmo";
                                var planetGravity =
                                    apiGateway.CalculateNaturalGravityAtPosition(basePosition) / 9.81f;
                                basePosition = PositionTools.FindCorrectHeightForPositionForDesiredGravity(
                                    basePosition, planetCenter, planetGravity / 2, apiGateway);
                                break;
                            case CaptureBaseType.Space:
                                prefabSubtypeId = "cth-capture-base-space";
                                basePosition = PositionTools.FindCorrectHeightForPositionForDesiredGravity(
                                    basePosition, planetCenter, 0.0f, apiGateway);
                                var outward = Vector3D.Normalize(basePosition - planetCenter);
                                basePosition += outward * 1000;
                                break;
                            default:
                                CthLogger.Error($"Unsupported capture base type: {baseType}");
                                continue;
                        }

                        CreateCaptureBase(planetInfo.Name, baseType, basePosition,
                            planetCenter, prefabSubtypeId, definitionManager, apiGateway, gameStateAccessor);
                        CthLogger.Info($"Created {baseType} base for {planetInfo.Name}");
                    }
                    else
                    {
                        CthLogger.Error($"Found no position for Capture Base {baseType} on {planetInfo.Name}.");
                    }
                }
            }
        }

        private static List<CaptureBaseType> GetRequiredBaseTypes(
            float planetRadius
        ) {
            if (planetRadius >= 60)
            {
                return new List<CaptureBaseType>
                {
                    CaptureBaseType.Ground,
                    CaptureBaseType.Atmosphere,
                    CaptureBaseType.Space
                };
            }

            if (planetRadius >= 20)
            {
                return new List<CaptureBaseType>
                {
                    CaptureBaseType.Ground,
                    CaptureBaseType.Atmosphere
                };
            }

            return new List<CaptureBaseType> { CaptureBaseType.Ground };
        }

        private static void CreateCaptureBase(
            string planetName,
            CaptureBaseType baseType,
            Vector3D position,
            Vector3D planetCenter,
            string prefabSubtypeId,
            IDefinitionManagerProvider manager,
            IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameStateAccessor
        ) {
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

        private static void HandleBaseSpawned(
            string planetName,
            CaptureBaseType baseType,
            List<CthCubeGrid> spawnedGrids,
            IGameStateAccessorProvider gameStateAccessor
        ) {
            foreach (var spawnedGrid in spawnedGrids)
            {
                spawnedGrid.SetName($"{planetName}-capture-base-{baseType}");
                spawnedGrid.SetDisplayName($"{planetName} Capture Base ({baseType})");

                gameStateAccessor.AddBaseToPlanet(new CaptureBaseData(
                    planetName,
                    spawnedGrid.Name,
                    spawnedGrid.DisplayName,
                    spawnedGrid.DisplayName,
                    baseType
                ));

                spawnedGrid.SetDestructibleBlocks(false);
                spawnedGrid.SetEditable(false);
                spawnedGrid.SetSave(true);

                CthLogger.Debug(
                    $"Handling spawn of capture base {spawnedGrid.Name} of type {baseType} on {planetName}.");
            }
        }
    }
}