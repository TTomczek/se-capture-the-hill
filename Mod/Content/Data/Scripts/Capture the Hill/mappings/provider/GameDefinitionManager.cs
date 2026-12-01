using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using Sandbox.Definitions;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public sealed class GameDefinitionManager : IDefinitionManagerProvider
    {
        public CthPrefabDefinition GetPrefabDefinition(string subTypeId)
        {
            var prefabDefinition = MyDefinitionManager.Static.GetPrefabDefinition(subTypeId);
            var cthPrefabDefinition = CthPrefabDefinition.FromMyPrefabDefinition(prefabDefinition);
            return cthPrefabDefinition;
        }
    }
}