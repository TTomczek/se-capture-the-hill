namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public static class StaticApiProvider
    {
        public static IApiGatewayProvider ApiGatewayProvider { get; set; } = new GameApiGateway();
        public static IDefinitionManagerProvider DefinitionManagerProvider { get; set; } = new GameDefinitionManager();
    }
}