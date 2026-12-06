using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Game.Entities;
using VRage.Game;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthCubeGrid
    {
        public List<CthGridCube> Cubes { get; set; }
        public string Name { get; private set; }
        public string DisplayName { get; private set; }
        public MatrixD WorldMatrix { get; }
        public bool DestructibleBlocks;
        public bool Editable;
        public bool Save;
        private readonly Action<bool> _setDestructibleBlocksOnMyGridObj;
        private readonly Action<bool> _setEditableOnMyGridObj;
        private readonly Action<bool> _setSaveOnMyGridObj;
        private readonly Action<string> _setNameOnMyGridObj;
        private readonly Action<string> _setDisplayNameOnMyGridObj;


        // Constructors

        public CthCubeGrid(List<CthGridCube> cubes, string name, string displayName, MatrixD worldMatrix,
            Action<string> setNameOnMyGridObj, Action<string> setDisplayNameOnMyGridObj,
            Action<bool> setDestructibleBlocksOnMyGridObj, Action<bool> setEditableOnMyGridObj,
            Action<bool> setSaveOnMyGridObj)
        {
            Cubes = cubes;
            Name = name;
            DisplayName = displayName;
            WorldMatrix = worldMatrix;
            _setNameOnMyGridObj = setNameOnMyGridObj;
            _setDisplayNameOnMyGridObj = setDisplayNameOnMyGridObj;
            _setDestructibleBlocksOnMyGridObj = setDestructibleBlocksOnMyGridObj;
            _setEditableOnMyGridObj = setEditableOnMyGridObj;
            _setSaveOnMyGridObj = setSaveOnMyGridObj;
        }

        // Methods

        public void SetName(string name)
        {
            Name = name;
            _setNameOnMyGridObj.Invoke(name);
        }

        public void SetDisplayName(string displayName)
        {
            DisplayName = displayName;
            _setDisplayNameOnMyGridObj.Invoke(displayName);
        }

        public void SetDestructibleBlocks(bool destructible)
        {
            DestructibleBlocks = destructible;
            _setDestructibleBlocksOnMyGridObj.Invoke(destructible);
        }

        public void SetEditable(bool editable)
        {
            Editable = editable;
            _setEditableOnMyGridObj.Invoke(editable);
        }

        public void SetSave(bool save)
        {
            Save = save;
            _setSaveOnMyGridObj.Invoke(save);
        }

        // Static methods for converting from MyCubeGrid to CthCubeGrid

        public static CthCubeGrid FromMyCubeGridBuilder(MyObjectBuilder_CubeGrid cubeGrid)
        {
            var cubes = CthGridCube.FromMyCubeBlockBuilders(cubeGrid.CubeBlocks);
            var cthCubeGrid = new CthCubeGrid(cubes, cubeGrid.Name, cubeGrid.DisplayName,
                new MatrixD(), null, null, null, null, null);
            return cthCubeGrid;
        }

        public static List<CthCubeGrid> FromMyCubeGridBuilders(IEnumerable<MyObjectBuilder_CubeGrid> cubeGrids)
        {
            var cthCubeGrids = new List<CthCubeGrid>();
            foreach (var cubeGrid in cubeGrids)
            {
                var cthCubeGrid = FromMyCubeGridBuilder(cubeGrid);
                cthCubeGrids.Add(cthCubeGrid);
            }

            return cthCubeGrids;
        }

        public static CthCubeGrid FromMyCubeGrid(MyCubeGrid cubeGrid)
        {
            var cubeBlocks = cubeGrid.GetBlocks().ToList();
            var cubes = CthGridCube.FromMyCubeBlocks(cubeBlocks);
            var cthCubeGrid = new CthCubeGrid(cubes, cubeGrid.Name, cubeGrid.DisplayName,
                cubeGrid.PositionComp.WorldMatrixRef,
                name => { cubeGrid.Name = name; },
                displayName => { cubeGrid.DisplayName = displayName; },
                destructible => { cubeGrid.DestructibleBlocks = destructible; },
                editable => { cubeGrid.Editable = editable; },
                save => { cubeGrid.Save = save; });


            return cthCubeGrid;
        }

        public static List<CthCubeGrid> FromMyCubeGrids(IEnumerable<MyCubeGrid> cubeGrids)
        {
            var cthCubeGrids = new List<CthCubeGrid>();
            foreach (var cubeGrid in cubeGrids)
            {
                var cthCubeGrid = FromMyCubeGrid(cubeGrid);
                cthCubeGrids.Add(cthCubeGrid);
            }

            return cthCubeGrids;
        }
    }
}