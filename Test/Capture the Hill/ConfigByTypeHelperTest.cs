using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class ConfigByTypeHelperTest
    {
        [TestMethod]
        public void GetValuesByBaseType_UsesProvidedConfiguration() {
            // Arrange: values differ by base type so each helper must use the supplied configuration.
            var configuration = new ModConfiguration(
                groundBaseCaptureTimeInSeconds: 11,
                atmosphereBaseCaptureTimeInSeconds: 22,
                spaceBaseCaptureTimeInSeconds: 33,
                groundBaseCaptureRadius: 44,
                atmosphereBaseCaptureRadius: 55,
                spaceBaseCaptureRadius: 66,
                groundBaseDiscoveryRadius: 77,
                atmosphereBaseDiscoveryRadius: 88,
                spaceBaseDiscoveryRadius: 99);

            // Act and Assert
            Assert.AreEqual(11, ConfigByTypeHelper.GetCaptureTimeByBaseType(CaptureBaseType.Ground, configuration));
            Assert.AreEqual(22, ConfigByTypeHelper.GetCaptureTimeByBaseType(CaptureBaseType.Atmosphere, configuration));
            Assert.AreEqual(33, ConfigByTypeHelper.GetCaptureTimeByBaseType(CaptureBaseType.Space, configuration));
            Assert.AreEqual(44, ConfigByTypeHelper.GetCaptureRadiusByBaseType(CaptureBaseType.Ground, configuration));
            Assert.AreEqual(55,
                ConfigByTypeHelper.GetCaptureRadiusByBaseType(CaptureBaseType.Atmosphere, configuration));
            Assert.AreEqual(66, ConfigByTypeHelper.GetCaptureRadiusByBaseType(CaptureBaseType.Space, configuration));
            Assert.AreEqual(77, ConfigByTypeHelper.GetDiscoveryRadiusByBaseType(CaptureBaseType.Ground, configuration));
            Assert.AreEqual(88,
                ConfigByTypeHelper.GetDiscoveryRadiusByBaseType(CaptureBaseType.Atmosphere, configuration));
            Assert.AreEqual(99, ConfigByTypeHelper.GetDiscoveryRadiusByBaseType(CaptureBaseType.Space, configuration));
        }
    }
}