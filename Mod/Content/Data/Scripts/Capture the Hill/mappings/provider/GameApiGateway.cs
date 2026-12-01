using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public class GameApiGateway : IApiGatewayProvider
    {
        public void SpawnPrefab(List<CthCubeGrid> spawnedCthGrids, string prefabSubtypeId, Vector3D position,
            Vector3D[] orientation, Action callback)
        {
            List<IMyCubeGrid> spawnedGrids = new List<IMyCubeGrid>();
            MyAPIGateway.PrefabManager.SpawnPrefab(
                spawnedGrids,
                prefabSubtypeId,
                position,
                orientation[0],
                orientation[1],
                Vector3.Zero,
                Vector3.Zero,
                null,
                SpawningOptions.UseOnlyWorldMatrix,
                0,
                true,
                callback
            );
            var castedSpawnedGrids = spawnedGrids.ConvertAll(grid => grid as MyCubeGrid).Where(grid => grid != null)
                .ToList();
            spawnedCthGrids.AddRange(CthCubeGrid.FromMyCubeGrids(castedSpawnedGrids));
        }

        public void GetEntities(List<CthEntity> entities, Func<IMyEntity, bool> collect)
        {
            var myEntities = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(myEntities, collect);
            entities.AddRange(CthEntity.FromMyEntities(myEntities));
        }

        public float CalculateNaturalGravityAtPosition(Vector3D position)
        {
            var gravityInterference = 0f;
            return MyAPIGateway.Physics.CalculateNaturalGravityAt(position, out gravityInterference).Length();
        }
    }
}