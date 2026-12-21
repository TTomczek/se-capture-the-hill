using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class PlanetSizeSettingsTest
    {
        /// Default bounds put exact boundary radii into the documented categories.
        [TestMethod]
        [DataRow(0.0, PlanetSizeCategory.Small)]
        [DataRow(9999.0, PlanetSizeCategory.Small)]
        [DataRow(10000.0, PlanetSizeCategory.Medium)]
        [DataRow(20000.0, PlanetSizeCategory.Medium)]
        [DataRow(20001.0, PlanetSizeCategory.Large)]
        [DataRow(40000.0, PlanetSizeCategory.Large)]
        [DataRow(40001.0, PlanetSizeCategory.ExtraLarge)]
        public void GetCategory_WithDefaultBounds_UsesInclusiveAndExclusiveBoundaries(
            double radius,
            PlanetSizeCategory expected
        ) {
            // Arrange
            var settings = new PlanetSizeSettings(new ModConfiguration());

            // Act
            var category = settings.GetCategory(radius);

            // Assert
            Assert.AreEqual(expected, category);
            Assert.AreEqual(0, settings.Issues.Count);
        }

        /// Overlapping bounds are rejected and replaced by the default bounds with a reported issue.
        [TestMethod]
        public void Constructor_WithOverlappingBounds_UsesDefaultBoundsAndReportsIssue() {
            // Arrange
            var configuration = new ModConfiguration();
            configuration.SmallPlanet.MaxRadiusKm = 15;

            // Act
            var settings = new PlanetSizeSettings(configuration);

            // Assert
            Assert.IsTrue(settings.Issues.ContainsKey("PlanetSizeCategoryBounds"));
            Assert.AreEqual(PlanetSizeCategory.Small, settings.GetCategory(9000));
            Assert.AreEqual(PlanetSizeCategory.Medium, settings.GetCategory(15000));
        }

        /// A gap between two categories is invalid because the categories must cover all radii.
        [TestMethod]
        public void Constructor_WithGapBetweenCategories_UsesDefaultBoundsAndReportsIssue() {
            // Arrange
            var configuration = new ModConfiguration();
            configuration.LargePlanet.MinRadiusKm = 25;

            // Act
            var settings = new PlanetSizeSettings(configuration);

            // Assert
            Assert.IsTrue(settings.Issues.ContainsKey("PlanetSizeCategoryBounds"));
            Assert.AreEqual(PlanetSizeCategory.Large, settings.GetCategory(22000));
        }

        /// Valid custom bounds replace the defaults.
        [TestMethod]
        public void GetCategory_WithValidCustomBounds_UsesConfiguredBounds() {
            // Arrange
            var configuration = new ModConfiguration();
            configuration.SmallPlanet.MaxRadiusKm = 5;
            configuration.MediumPlanet.MinRadiusKm = 5;

            // Act
            var settings = new PlanetSizeSettings(configuration);

            // Assert
            Assert.AreEqual(0, settings.Issues.Count);
            Assert.AreEqual(PlanetSizeCategory.Medium, settings.GetCategory(7000));
        }

        /// Negative counts and minimum above maximum only reset the affected type and category.
        [TestMethod]
        public void Constructor_WithInvalidCountRanges_UsesDefaultOnlyForAffectedRange() {
            // Arrange
            var configuration = new ModConfiguration();
            configuration.MediumPlanet.MinGroundBases = -1;
            configuration.MediumPlanet.MinSpaceBases = 3;
            configuration.MediumPlanet.MaxSpaceBases = 2;
            configuration.LargePlanet.MinGroundBases = 7;
            configuration.LargePlanet.MaxGroundBases = 9;

            // Act
            var settings = new PlanetSizeSettings(configuration);

            // Assert
            Assert.AreEqual(2, settings.Issues.Count);
            Assert.AreEqual(1, settings.GetCountRange(PlanetSizeCategory.Medium, CaptureBaseType.Ground).Min);
            Assert.AreEqual(2, settings.GetCountRange(PlanetSizeCategory.Medium, CaptureBaseType.Ground).Max);
            Assert.AreEqual(1, settings.GetCountRange(PlanetSizeCategory.Medium, CaptureBaseType.Space).Min);
            Assert.AreEqual(2, settings.GetCountRange(PlanetSizeCategory.Medium, CaptureBaseType.Space).Max);
            Assert.AreEqual(7, settings.GetCountRange(PlanetSizeCategory.Large, CaptureBaseType.Ground).Min);
            Assert.AreEqual(9, settings.GetCountRange(PlanetSizeCategory.Large, CaptureBaseType.Ground).Max);
        }

        /// Missing values fall back to defaults without reporting an issue.
        [TestMethod]
        public void Constructor_WithMissingValues_UsesDefaultsSilently() {
            // Arrange
            var configuration = new ModConfiguration
            {
                SmallPlanet = new PlanetCategoryConfiguration(),
                ExtraLargePlanet = null
            };

            // Act
            var settings = new PlanetSizeSettings(configuration);

            // Assert
            Assert.AreEqual(0, settings.Issues.Count);
            Assert.AreEqual(3, settings.GetCountRange(PlanetSizeCategory.ExtraLarge, CaptureBaseType.Ground).Min);
            Assert.AreEqual(0.55, settings.GetAtmosphereBand(PlanetSizeCategory.Small)[0], 1e-9);
            Assert.AreEqual(0.65, settings.GetAtmosphereBand(PlanetSizeCategory.Small)[1], 1e-9);
        }

        /// An atmosphere band outside 0-100% is replaced by the default band.
        [TestMethod]
        public void Constructor_WithInvalidAtmosphereBand_UsesDefaultBandAndReportsIssue() {
            // Arrange
            var configuration = new ModConfiguration();
            configuration.LargePlanet.AtmosphereBandMinPercent = 70;
            configuration.LargePlanet.AtmosphereBandMaxPercent = 120;

            // Act
            var settings = new PlanetSizeSettings(configuration);

            // Assert
            Assert.AreEqual(1, settings.Issues.Count);
            Assert.AreEqual(0.55, settings.GetAtmosphereBand(PlanetSizeCategory.Large)[0], 1e-9);
        }
    }
}