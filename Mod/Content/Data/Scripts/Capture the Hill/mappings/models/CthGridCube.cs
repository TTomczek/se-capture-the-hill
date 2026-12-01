using System.Collections.Generic;
using VRage.Game;
using VRage.Game.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthGridCube
    {
        public int MinY { get; set; }

        // Constructors

        public CthGridCube(int minY)
        {
            MinY = minY;
        }

        public CthGridCube()
        {
            MinY = 0;
        }

        // Methods

        // Static methods to convert from IMySlimBlock to CthGridCube

        public static CthGridCube FromMyCubeBlock(IMySlimBlock cubeBlock)
        {
            var cthGridCube = new CthGridCube();
            cthGridCube.MinY = cubeBlock.Min.Y;
            return cthGridCube;
        }

        public static List<CthGridCube> FromMyCubeBlocks(IEnumerable<IMySlimBlock> cubeBlocks)
        {
            var cthGridCubes = new List<CthGridCube>();
            foreach (var cubeBlock in cubeBlocks)
            {
                var cthGridCube = FromMyCubeBlock(cubeBlock);
                cthGridCubes.Add(cthGridCube);
            }

            return cthGridCubes;
        }

        public static CthGridCube FromMyCubeBlockBuilder(MyObjectBuilder_CubeBlock cubeBlockBuilder)
        {
            var cthGridCube = new CthGridCube();
            cthGridCube.MinY = cubeBlockBuilder.Min.Y;
            return cthGridCube;
        }

        public static List<CthGridCube> FromMyCubeBlockBuilders(
            IEnumerable<MyObjectBuilder_CubeBlock> cubeBlockBuilders)
        {
            var cthGridCubes = new List<CthGridCube>();
            foreach (var cubeBlockBuilder in cubeBlockBuilders)
            {
                var cthGridCube = FromMyCubeBlockBuilder(cubeBlockBuilder);
                cthGridCubes.Add(cthGridCube);
            }

            return cthGridCubes;
        }
    }
}