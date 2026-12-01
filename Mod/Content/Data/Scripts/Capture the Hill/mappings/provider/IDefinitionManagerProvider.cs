using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public interface IDefinitionManagerProvider
    {
        CthPrefabDefinition GetPrefabDefinition(string subTypeId);
    }
}