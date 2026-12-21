using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    public struct BaseCountRange
    {
        public int Min;
        public int Max;

        public BaseCountRange(
            int min,
            int max
        ) {
            Min = min;
            Max = max;
        }
    }

    /// <summary>
    /// Validated view on the planet size category settings. Invalid values are replaced by defaults and
    /// reported through <see cref="Issues"/>.
    /// </summary>
    public class PlanetSizeSettings
    {
        private static readonly PlanetSizeCategory[] Categories =
        {
            PlanetSizeCategory.Small,
            PlanetSizeCategory.Medium,
            PlanetSizeCategory.Large,
            PlanetSizeCategory.ExtraLarge
        };

        private readonly Dictionary<PlanetSizeCategory, Bounds> _bounds =
            new Dictionary<PlanetSizeCategory, Bounds>();

        private readonly Dictionary<string, BaseCountRange> _counts = new Dictionary<string, BaseCountRange>();

        private readonly Dictionary<PlanetSizeCategory, double[]> _atmosphereBands =
            new Dictionary<PlanetSizeCategory, double[]>();

        /// <summary>Setting name and description of every invalid value that was replaced by a default.</summary>
        public Dictionary<string, string> Issues { get; } = new Dictionary<string, string>();

        public PlanetSizeSettings(
            ModConfiguration configuration
        ) {
            var raw = new Dictionary<PlanetSizeCategory, PlanetCategoryConfiguration>();
            foreach (var category in Categories)
            {
                raw[category] = GetConfiguredCategory(configuration, category) ??
                                new PlanetCategoryConfiguration();
            }

            ResolveBounds(raw);
            foreach (var category in Categories)
            {
                var defaults = PlanetCategoryConfiguration.CreateDefault(category);
                var configured = raw[category];
                ResolveCount(category, CaptureBaseType.Ground, configured.MinGroundBases,
                    configured.MaxGroundBases, defaults.MinGroundBases.Value, defaults.MaxGroundBases.Value);
                ResolveCount(category, CaptureBaseType.Atmosphere, configured.MinAtmosphereBases,
                    configured.MaxAtmosphereBases, defaults.MinAtmosphereBases.Value,
                    defaults.MaxAtmosphereBases.Value);
                ResolveCount(category, CaptureBaseType.Space, configured.MinSpaceBases,
                    configured.MaxSpaceBases, defaults.MinSpaceBases.Value, defaults.MaxSpaceBases.Value);
                ResolveAtmosphereBand(category, configured, defaults);
            }
        }

        public PlanetSizeCategory GetCategory(
            double radiusMeters
        ) {
            var radiusKm = radiusMeters / 1000.0;
            foreach (var category in Categories)
            {
                if (_bounds[category].Contains(radiusKm))
                {
                    return category;
                }
            }

            return PlanetSizeCategory.ExtraLarge;
        }

        public BaseCountRange GetCountRange(
            PlanetSizeCategory category,
            CaptureBaseType baseType
        ) {
            return _counts[CountKey(category, baseType)];
        }

        /// <returns>Lower and upper bound of the atmosphere band as fractions of the atmosphere thickness.</returns>
        public double[] GetAtmosphereBand(
            PlanetSizeCategory category
        ) {
            return _atmosphereBands[category];
        }

        private static PlanetCategoryConfiguration GetConfiguredCategory(
            ModConfiguration configuration,
            PlanetSizeCategory category
        ) {
            if (configuration == null)
            {
                return null;
            }

            switch (category)
            {
                case PlanetSizeCategory.Small:
                    return configuration.SmallPlanet;
                case PlanetSizeCategory.Medium:
                    return configuration.MediumPlanet;
                case PlanetSizeCategory.Large:
                    return configuration.LargePlanet;
                default:
                    return configuration.ExtraLargePlanet;
            }
        }

        private static string CountKey(
            PlanetSizeCategory category,
            CaptureBaseType baseType
        ) {
            return category + ":" + baseType;
        }

        private void ResolveBounds(
            Dictionary<PlanetSizeCategory, PlanetCategoryConfiguration> raw
        ) {
            var configuredBounds = new Dictionary<PlanetSizeCategory, Bounds>();
            foreach (var category in Categories)
            {
                var defaults = PlanetCategoryConfiguration.CreateDefault(category);
                var configured = raw[category];
                configuredBounds[category] = new Bounds(
                    configured.MinRadiusKm ?? defaults.MinRadiusKm.Value,
                    configured.MinRadiusInclusive ?? defaults.MinRadiusInclusive.Value,
                    configured.MaxRadiusKm ?? defaults.MaxRadiusKm.Value,
                    configured.MaxRadiusInclusive ?? defaults.MaxRadiusInclusive.Value);
            }

            if (AreBoundsValid(configuredBounds))
            {
                foreach (var category in Categories)
                {
                    _bounds[category] = configuredBounds[category];
                }

                return;
            }

            Issues["PlanetSizeCategoryBounds"] =
                "Planet size category bounds are invalid (they must not overlap and must cover all radii starting at 0); using default category bounds.";
            foreach (var category in Categories)
            {
                var defaults = PlanetCategoryConfiguration.CreateDefault(category);
                _bounds[category] = new Bounds(defaults.MinRadiusKm.Value, defaults.MinRadiusInclusive.Value,
                    defaults.MaxRadiusKm.Value, defaults.MaxRadiusInclusive.Value);
            }
        }

        private static bool AreBoundsValid(
            Dictionary<PlanetSizeCategory, Bounds> bounds
        ) {
            for (var i = 0; i < Categories.Length; i++)
            {
                var current = bounds[Categories[i]];
                if (double.IsNaN(current.Min) || double.IsNaN(current.Max) || current.Min < 0 ||
                    current.Min >= current.Max)
                {
                    return false;
                }

                if (i == 0 && (current.Min != 0 || !current.MinInclusive))
                {
                    return false;
                }

                if (i == Categories.Length - 1)
                {
                    if (!double.IsPositiveInfinity(current.Max))
                    {
                        return false;
                    }

                    continue;
                }

                var next = bounds[Categories[i + 1]];
                // Neighbours must share their boundary value and exactly one of them owns it.
                if (current.Max != next.Min || current.MaxInclusive == next.MinInclusive)
                {
                    return false;
                }
            }

            return true;
        }

        private void ResolveCount(
            PlanetSizeCategory category,
            CaptureBaseType baseType,
            int? configuredMin,
            int? configuredMax,
            int defaultMin,
            int defaultMax
        ) {
            var min = configuredMin ?? defaultMin;
            var max = configuredMax ?? defaultMax;
            if (min >= 0 && max >= min)
            {
                _counts[CountKey(category, baseType)] = new BaseCountRange(min, max);
                return;
            }

            Issues[$"{category}Planet{baseType}BaseCount"] =
                $"Invalid {baseType} base count range {min}-{max} for {category} planets; using default {defaultMin}-{defaultMax}.";
            _counts[CountKey(category, baseType)] = new BaseCountRange(defaultMin, defaultMax);
        }

        private void ResolveAtmosphereBand(
            PlanetSizeCategory category,
            PlanetCategoryConfiguration configured,
            PlanetCategoryConfiguration defaults
        ) {
            var min = configured.AtmosphereBandMinPercent ?? defaults.AtmosphereBandMinPercent.Value;
            var max = configured.AtmosphereBandMaxPercent ?? defaults.AtmosphereBandMaxPercent.Value;
            if (!double.IsNaN(min) && !double.IsNaN(max) && min >= 0 && max >= min && max <= 100)
            {
                _atmosphereBands[category] = new[] { min / 100.0, max / 100.0 };
                return;
            }

            Issues[$"{category}PlanetAtmosphereBand"] =
                $"Invalid atmosphere band {min}%-{max}% for {category} planets; using default {defaults.AtmosphereBandMinPercent}%-{defaults.AtmosphereBandMaxPercent}%.";
            _atmosphereBands[category] = new[]
            {
                defaults.AtmosphereBandMinPercent.Value / 100.0, defaults.AtmosphereBandMaxPercent.Value / 100.0
            };
        }

        private struct Bounds
        {
            public readonly double Min;
            public readonly bool MinInclusive;
            public readonly double Max;
            public readonly bool MaxInclusive;

            public Bounds(
                double min,
                bool minInclusive,
                double max,
                bool maxInclusive
            ) {
                Min = min;
                MinInclusive = minInclusive;
                Max = max;
                MaxInclusive = maxInclusive;
            }

            public bool Contains(
                double value
            ) {
                var aboveMin = MinInclusive ? value >= Min : value > Min;
                var belowMax = MaxInclusive ? value <= Max : value < Max;
                return aboveMin && belowMax;
            }
        }
    }
}