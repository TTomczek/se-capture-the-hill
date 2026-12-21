using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Game.Entities;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthCubeGrid
    {
        public List<CthGridCube> Cubes { get; set; }
        public string Name { get; private set; }
        public string DisplayName { get; private set; }
        public Vector3D Position { get; private set; }
        public bool IsStatic { get; private set; }
        public MyCubeSize GridSize { get; set; }
        public bool DestructibleBlocks { get; private set; }
        public bool Editable { get; private set; }
        public bool Save { get; private set; }
        public List<long> OwnerIds { get; set; }
        public List<long> PilotIdentityIds { get; set; } = new List<long>();
        public long EntityId { get; private set; }
        private readonly Action<bool> _setDestructibleBlocksOnMyGridObj;
        private readonly Action<bool> _setEditableOnMyGridObj;
        private readonly Action<bool> _setSaveOnMyGridObj;
        private readonly Action<string> _setNameOnMyGridObj;
        private readonly Action<string> _setDisplayNameOnMyGridObj;
        private readonly Action<long, MyOwnershipShareModeEnum> _changeGridOwnerOnMyGridObj;


        // Constructors

        public CthCubeGrid(
            List<CthGridCube> cubes,
            string name,
            string displayName,
            Vector3D position,
            bool isStatic = false,
            MyCubeSize gridSize = MyCubeSize.Small,
            List<long> ownerIds = null,
            long entityId = 0,
            Action<string> setNameOnMyGridObj = null,
            Action<string> setDisplayNameOnMyGridObj = null,
            Action<bool> setDestructibleBlocksOnMyGridObj = null,
            Action<bool> setEditableOnMyGridObj = null,
            Action<bool> setSaveOnMyGridObj = null,
            Action<long, MyOwnershipShareModeEnum> changeGridOwnerOnMyGridObj = null
        ) {
            Cubes = cubes;
            Name = name;
            DisplayName = displayName;
            Position = position;
            IsStatic = isStatic;
            GridSize = gridSize;
            OwnerIds = ownerIds ?? new List<long>();
            EntityId = entityId;
            _setNameOnMyGridObj = setNameOnMyGridObj ?? (nameParam => { });
            _setDisplayNameOnMyGridObj = setDisplayNameOnMyGridObj ?? (displayNameParam => { });
            _changeGridOwnerOnMyGridObj = changeGridOwnerOnMyGridObj ?? ((playerId, shareMode) => { });
            _setDestructibleBlocksOnMyGridObj = setDestructibleBlocksOnMyGridObj ?? (destructible => { });
            _setEditableOnMyGridObj = setEditableOnMyGridObj ?? (editable => { });
            _setSaveOnMyGridObj = setSaveOnMyGridObj ?? (save => { });
        }

        // Methods

        public void SetName(
            string name
        ) {
            Name = name;
            _setNameOnMyGridObj.Invoke(name);
        }

        public void SetDisplayName(
            string displayName
        ) {
            DisplayName = displayName;
            _setDisplayNameOnMyGridObj.Invoke(displayName);
        }

        public void SetDestructibleBlocks(
            bool destructible
        ) {
            DestructibleBlocks = destructible;
            _setDestructibleBlocksOnMyGridObj.Invoke(destructible);
        }

        public void SetEditable(
            bool editable
        ) {
            Editable = editable;
            _setEditableOnMyGridObj.Invoke(editable);
        }

        public void SetSave(
            bool save
        ) {
            Save = save;
            _setSaveOnMyGridObj.Invoke(save);
        }

        public void ChangeGridOwner(
            long playerId,
            MyOwnershipShareModeEnum shareMode
        ) {
            _changeGridOwnerOnMyGridObj.Invoke(playerId, shareMode);
        }

        // Static methods for converting from MyCubeGrid to CthCubeGrid

        public static CthCubeGrid FromMyCubeGridBuilder(
            MyObjectBuilder_CubeGrid cubeGrid
        ) {
            var cubes = CthGridCube.FromMyCubeBlockBuilders(cubeGrid.CubeBlocks);
            var cthCubeGrid = new CthCubeGrid(cubes, cubeGrid.Name, cubeGrid.DisplayName, new Vector3D(),
                cubeGrid.IsStatic, cubeGrid.GridSizeEnum, entityId: cubeGrid.EntityId);
            return cthCubeGrid;
        }

        public static List<CthCubeGrid> FromMyCubeGridBuilders(
            IEnumerable<MyObjectBuilder_CubeGrid> cubeGrids
        ) {
            var cthCubeGrids = new List<CthCubeGrid>();
            foreach (var cubeGrid in cubeGrids)
            {
                var cthCubeGrid = FromMyCubeGridBuilder(cubeGrid);
                cthCubeGrids.Add(cthCubeGrid);
            }

            return cthCubeGrids;
        }

        public static CthCubeGrid FromMyCubeGrid(
            MyCubeGrid cubeGrid
        ) {
            var cubeBlocks = cubeGrid.GetBlocks().ToList();
            var cubes = CthGridCube.FromMyCubeBlocks(cubeBlocks);
            var cthCubeGrid = new CthCubeGrid(cubes, cubeGrid.Name, cubeGrid.DisplayName,
                cubeGrid.PositionComp.GetPosition(),
                cubeGrid.IsStatic,
                cubeGrid.GridSizeEnum,
                cubeGrid.BigOwners,
                cubeGrid.EntityId,
                name => { cubeGrid.Name = name; },
                displayName => { cubeGrid.DisplayName = displayName; },
                destructible => { cubeGrid.DestructibleBlocks = destructible; },
                editable => { cubeGrid.Editable = editable; },
                save => { cubeGrid.Save = save; },
                cubeGrid.ChangeGridOwner);

            cthCubeGrid.PilotIdentityIds = cubeGrid.GetFatBlocks<MyShipController>()
                .Where(controller => controller.Pilot != null)
                .Select(controller => ((IMyCharacter)controller.Pilot).ControllerInfo.ControllingIdentityId)
                .Where(identityId => identityId != 0)
                .ToList();


            return cthCubeGrid;
        }

        public static List<CthCubeGrid> FromMyCubeGrids(
            IEnumerable<MyCubeGrid> cubeGrids
        ) {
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