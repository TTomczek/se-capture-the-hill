using System.Collections.Generic;
using Sandbox.Definitions;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthPrefabDefinition
    {
        public List<CthCubeGrid> CubeGrids { get; set; }

        public CthPrefabDefinition(List<CthCubeGrid> cubeGrids)
        {
            CubeGrids = cubeGrids;
        }

        public CthPrefabDefinition()
        {
            CubeGrids = new List<CthCubeGrid>();
        }

        public static CthPrefabDefinition FromMyPrefabDefinition(MyPrefabDefinition prefabDefinition)
        {
            var cubeGrids = CthCubeGrid.FromMyCubeGridBuilders(prefabDefinition.CubeGrids);
            var cthPrefabDefinition = new CthPrefabDefinition();
            cthPrefabDefinition.CubeGrids = cubeGrids;
            return cthPrefabDefinition;
        }

        public static List<CthPrefabDefinition> FromMyPrefabDefinitions(List<MyPrefabDefinition> prefabDefinitions)
        {
            var cthPrefabDefinitions = new List<CthPrefabDefinition>();
            foreach (var prefabDefinition in prefabDefinitions)
            {
                var cthPrefabDefinition = FromMyPrefabDefinition(prefabDefinition);
                cthPrefabDefinitions.Add(cthPrefabDefinition);
            }

            return cthPrefabDefinitions;
        }
    }
}