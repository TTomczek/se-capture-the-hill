using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    public static class ConfigByTypeHelper
    {
        public static int GetDiscoveryRadiusByBaseType(
            CaptureBaseType baseType,
            ModConfiguration modConfiguration
        ) {
            switch (baseType)
            {
                case CaptureBaseType.Ground:
                    return modConfiguration.GroundBaseDiscoveryRadius;
                case CaptureBaseType.Atmosphere:
                    return modConfiguration.AtmosphereBaseDiscoveryRadius;
                case CaptureBaseType.Space:
                    return modConfiguration.SpaceBaseDiscoveryRadius;
                default:
                    CthLogger.Error(
                        $"Unknown capture base type: {baseType} for discovery radius, Using space base discovery radius as fallback");
                    return modConfiguration.SpaceBaseDiscoveryRadius;
            }
        }

        public static int GetCaptureRadiusByBaseType(
            CaptureBaseType baseType,
            ModConfiguration modConfiguration
        ) {
            switch (baseType)
            {
                case CaptureBaseType.Ground:
                    return modConfiguration.GroundBaseCaptureRadius;
                case CaptureBaseType.Atmosphere:
                    return modConfiguration.AtmosphereBaseCaptureRadius;
                case CaptureBaseType.Space:
                    return modConfiguration.SpaceBaseCaptureRadius;
                default:
                    CthLogger.Error(
                        $"Unknown capture base type: {baseType} for capture radius, Using space base capture radius as fallback");
                    return modConfiguration.SpaceBaseCaptureRadius;
            }
        }

        public static int GetCaptureTimeByBaseType(
            CaptureBaseType baseType,
            ModConfiguration modConfiguration
        ) {
            switch (baseType)
            {
                case CaptureBaseType.Ground:
                    return modConfiguration.GroundBaseCaptureTimeInSeconds;
                case CaptureBaseType.Atmosphere:
                    return modConfiguration.AtmosphereBaseCaptureTimeInSeconds;
                case CaptureBaseType.Space:
                    return modConfiguration.SpaceBaseCaptureTimeInSeconds;
                default:
                    CthLogger.Error(
                        $"Unknown capture base type: {baseType} for capture time, Using space base time as fallback");
                    return modConfiguration.SpaceBaseCaptureTimeInSeconds;
            }
        }
    }
}