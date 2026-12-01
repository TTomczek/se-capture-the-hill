using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHillTest.Capture_the_Hill.test_impls
{
    public class TestDefinitionManager : IDefinitionManagerProvider
    {
        public CthPrefabDefinition GetPrefabDefinition(string subTypeId)
        {
            return new CthPrefabDefinition();
        }
    }
}