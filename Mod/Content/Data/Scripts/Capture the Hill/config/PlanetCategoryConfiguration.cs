using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    /// <summary>
    /// Settings of one planet size category. Radii are in kilometers, the atmosphere band in percent of the
    /// atmosphere thickness. A missing (null) value falls back to the default of the category.
    /// </summary>
    public class PlanetCategoryConfiguration
    {
        public double? MinRadiusKm;
        public bool? MinRadiusInclusive;
        public double? MaxRadiusKm;
        public bool? MaxRadiusInclusive;

        public int? MinGroundBases;
        public int? MaxGroundBases;
        public int? MinAtmosphereBases;
        public int? MaxAtmosphereBases;
        public int? MinSpaceBases;
        public int? MaxSpaceBases;

        public double? AtmosphereBandMinPercent;
        public double? AtmosphereBandMaxPercent;

        public PlanetCategoryConfiguration() {
        }

        public PlanetCategoryConfiguration(
            double minRadiusKm,
            bool minRadiusInclusive,
            double maxRadiusKm,
            bool maxRadiusInclusive,
            int minGroundBases,
            int maxGroundBases,
            int minAtmosphereBases,
            int maxAtmosphereBases,
            int minSpaceBases,
            int maxSpaceBases,
            double atmosphereBandMinPercent = 55,
            double atmosphereBandMaxPercent = 65
        ) {
            MinRadiusKm = minRadiusKm;
            MinRadiusInclusive = minRadiusInclusive;
            MaxRadiusKm = maxRadiusKm;
            MaxRadiusInclusive = maxRadiusInclusive;
            MinGroundBases = minGroundBases;
            MaxGroundBases = maxGroundBases;
            MinAtmosphereBases = minAtmosphereBases;
            MaxAtmosphereBases = maxAtmosphereBases;
            MinSpaceBases = minSpaceBases;
            MaxSpaceBases = maxSpaceBases;
            AtmosphereBandMinPercent = atmosphereBandMinPercent;
            AtmosphereBandMaxPercent = atmosphereBandMaxPercent;
        }

        public static PlanetCategoryConfiguration CreateDefault(
            PlanetSizeCategory category
        ) {
            switch (category)
            {
                case PlanetSizeCategory.Small:
                    return new PlanetCategoryConfiguration(0, true, 10, false, 1, 2, 0, 1, 0, 0);
                case PlanetSizeCategory.Medium:
                    return new PlanetCategoryConfiguration(10, true, 20, true, 1, 2, 0, 1, 1, 2);
                case PlanetSizeCategory.Large:
                    return new PlanetCategoryConfiguration(20, false, 40, true, 2, 4, 2, 3, 1, 2);
                default:
                    return new PlanetCategoryConfiguration(40, false, double.PositiveInfinity, false, 3, 5, 2, 3, 2,
                        3);
            }
        }
    }
}