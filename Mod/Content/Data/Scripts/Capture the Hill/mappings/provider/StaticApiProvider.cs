using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public static class StaticApiProvider
    {
        public static IApiGatewayProvider ApiGatewayProvider { get; set; } = new GameApiGateway();
        public static IDefinitionManagerProvider DefinitionManagerProvider { get; set; } = new GameDefinitionManager();
        public static IGameStateAccessorProvider GameStateAccessorProvider { get; set; } = new GameStateAccessor();
    }
}