using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using Sandbox.Definitions;
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public sealed class GameBonusBlockProvider : IBonusBlockProvider
    {
        private const string RefineryYieldUpgrade = "Effectiveness";

        private sealed class BlockModifier
        {
            public IMyCubeBlock Block;
            public Action<float> SetFactor;
            public Action Release;
        }

        private Dictionary<long, BlockModifier> _modifiers = new Dictionary<long, BlockModifier>();

        public List<CthBonusBlock> GetBonusBlocks() {
            var result = new List<CthBonusBlock>();
            var seen = new Dictionary<long, BlockModifier>();
            var entities = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(entities, entity => entity is IMyCubeGrid);
            var slimBlocks = new List<IMySlimBlock>();
            foreach (var grid in entities.OfType<IMyCubeGrid>())
            {
                // Projections and placement previews have no physics
                if (grid.Physics == null)
                {
                    continue;
                }

                slimBlocks.Clear();
                grid.GetBlocks(slimBlocks, slim => slim.FatBlock != null);
                var gridOwner = grid.BigOwners != null && grid.BigOwners.Count > 0 ? grid.BigOwners[0] : 0;
                foreach (var slimBlock in slimBlocks)
                {
                    var block = slimBlock.FatBlock;
                    var bonusType = GetBonusType(block);
                    if (bonusType == null)
                    {
                        continue;
                    }

                    BlockModifier modifier;
                    if (!_modifiers.TryGetValue(block.EntityId, out modifier) || modifier.Block != block)
                    {
                        modifier = CreateModifier(block, bonusType.Value);
                        if (modifier == null)
                        {
                            continue;
                        }
                    }

                    seen[block.EntityId] = modifier;
                    result.Add(new CthBonusBlock(block.EntityId, bonusType.Value,
                        block.OwnerId != 0 ? block.OwnerId : gridOwner, modifier.SetFactor));
                }
            }

            foreach (var entry in _modifiers)
            {
                BlockModifier current;
                if (!seen.TryGetValue(entry.Key, out current) || current != entry.Value)
                {
                    Release(entry.Value);
                }
            }

            _modifiers = seen;
            return result;
        }

        public void Reset() {
            foreach (var modifier in _modifiers.Values)
            {
                Release(modifier);
            }

            _modifiers.Clear();
        }

        private static void Release(
            BlockModifier modifier
        ) {
            try
            {
                modifier.Release();
            }
            catch (Exception exception)
            {
                CthLogger.Warning($"Failed to remove the special base bonus from a block: {exception}");
            }
        }

        private static SpecialBonusType? GetBonusType(
            IMyCubeBlock block
        ) {
            if (block is IMyThrust)
            {
                var definition =
                    MyDefinitionManager.Static.GetCubeBlockDefinition(block.BlockDefinition) as MyThrustDefinition;
                var thrusterType = definition == null ? null : definition.ThrusterType.String;
                if (thrusterType == "Atmospheric" || thrusterType == "Hydrogen")
                {
                    return SpecialBonusType.AtmosphericAndHydrogenThrusterConsumption;
                }

                return thrusterType == "Ion" ? SpecialBonusType.IonThrusterConsumption : (SpecialBonusType?)null;
            }

            if (block is IMyShipDrill)
            {
                return SpecialBonusType.MinedResources;
            }

            if (block is IMyRefinery)
            {
                return SpecialBonusType.RefineryYield;
            }

            switch (block.BlockDefinition.TypeIdString)
            {
                case "MyObjectBuilder_HydrogenEngine":
                    return SpecialBonusType.HydrogenEnginePower;
                case "MyObjectBuilder_WindTurbine":
                    return SpecialBonusType.WindTurbinePower;
                case "MyObjectBuilder_SolarPanel":
                    return SpecialBonusType.SolarPanelPower;
                default:
                    return null;
            }
        }

        private static BlockModifier CreateModifier(
            IMyCubeBlock block,
            SpecialBonusType bonusType
        ) {
            var thrust = block as IMyThrust;
            if (thrust != null)
            {
                return Composed(block, () => thrust.PowerConsumptionMultiplier,
                    value => thrust.PowerConsumptionMultiplier = value);
            }

            var drill = block as IMyShipDrill;
            if (drill != null)
            {
                return Composed(block, () => drill.DrillHarvestMultiplier,
                    value => drill.DrillHarvestMultiplier = value);
            }

            if (bonusType == SpecialBonusType.RefineryYield)
            {
                if (!block.UpgradeValues.ContainsKey(RefineryYieldUpgrade))
                {
                    return null;
                }

                return Composed(block, () => block.UpgradeValues[RefineryYieldUpgrade],
                    value => block.UpgradeValues[RefineryYieldUpgrade] = value);
            }

            var source = block.Components.Get<MyResourceSourceComponent>();
            if (source == null)
            {
                return null;
            }

            var output = new OverwrittenValue(() => source.MaxOutput, value => source.SetMaxOutput(value));
            MyResourceOutputChangedDelegate onChanged =
                (MyDefinitionId resource, float oldOutput, MyResourceSourceComponent changed) => output.Reapply();
            source.MaxOutputChanged += onChanged;
            return new BlockModifier
            {
                Block = block,
                SetFactor = output.SetFactor,
                Release = () =>
                {
                    source.MaxOutputChanged -= onChanged;
                    output.SetFactor(1);
                }
            };
        }

        private static BlockModifier Composed(
            IMyCubeBlock block,
            Func<float> get,
            Action<float> set
        ) {
            var value = new ComposedValue(get, set);
            return new BlockModifier
            {
                Block = block,
                SetFactor = value.SetFactor,
                Release = () => value.SetFactor(1)
            };
        }
    }
}