using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public interface IApiGatewayProvider
    {
        void SpawnPrefab(List<CthCubeGrid> spawnedCthGrids, string prefabSubtypeId, Vector3D position,
            Vector3D[] orientation, Action callback);

        void GetEntities(List<CthEntity> entities, Func<IMyEntity, bool> collect);
        float CalculateNaturalGravityAtPosition(Vector3D position);
    }
}