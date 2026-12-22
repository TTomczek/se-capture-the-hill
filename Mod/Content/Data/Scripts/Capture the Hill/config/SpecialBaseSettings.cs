using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    /// <summary>
    /// Validated view on the special base settings (requirement 0012). Invalid values are replaced or ignored and
    /// reported through <see cref="Issues"/>.
    /// </summary>
    public class SpecialBaseSettings
    {
        public const double DefaultProbabilityPercent = 30;

        private readonly Dictionary<CaptureBaseType, double> _probabilities =
            new Dictionary<CaptureBaseType, double>();

        private readonly Dictionary<CaptureBaseType, List<SpecialBaseDefinition>> _options =
            new Dictionary<CaptureBaseType, List<SpecialBaseDefinition>>();

        public Dictionary<string, string> Issues { get; } = new Dictionary<string, string>();

        public SpecialBaseSettings(
            ModConfiguration configuration
        ) {
            Resolve(CaptureBaseType.Ground, configuration.GroundSpecialBaseProbabilityPercent,
                configuration.GroundSpecialBases);
            Resolve(CaptureBaseType.Atmosphere, configuration.AtmosphereSpecialBaseProbabilityPercent,
                configuration.AtmosphereSpecialBases);
            Resolve(CaptureBaseType.Space, configuration.SpaceSpecialBaseProbabilityPercent,
                configuration.SpaceSpecialBases);
        }

        public double GetProbabilityPercent(
            CaptureBaseType baseType
        ) {
            return _probabilities[baseType];
        }

        public IList<SpecialBaseDefinition> GetOptions(
            CaptureBaseType baseType
        ) {
            return _options[baseType];
        }

        private void Resolve(
            CaptureBaseType baseType,
            string configuredProbability,
            List<string> configuredNames
        ) {
            _probabilities[baseType] = ResolveProbability(baseType, configuredProbability);
            _options[baseType] = ResolveOptions(baseType, configuredNames);
        }

        private double ResolveProbability(
            CaptureBaseType baseType,
            string configured
        ) {
            if (string.IsNullOrWhiteSpace(configured))
            {
                return DefaultProbabilityPercent;
            }

            double value;
            if (double.TryParse(configured.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                value >= 0 && value <= 100)
            {
                return value;
            }

            Issues[$"{baseType}SpecialBaseProbabilityPercent"] =
                $"Invalid {baseType} special base probability '{configured}' (allowed: 0-100); using default {DefaultProbabilityPercent}%.";
            return DefaultProbabilityPercent;
        }

        private List<SpecialBaseDefinition> ResolveOptions(
            CaptureBaseType baseType,
            List<string> configuredNames
        ) {
            // XML deserialization can turn a missing list into an empty one, so both mean "not configured".
            if (configuredNames == null || configuredNames.Count == 0)
            {
                return SpecialBaseCatalog.All.Where(definition => definition.BaseType == baseType).ToList();
            }

            var options = new List<SpecialBaseDefinition>();
            var ignored = new List<string>();
            foreach (var name in configuredNames)
            {
                var definition = SpecialBaseCatalog.FindByName(name);
                if (definition == null)
                {
                    ignored.Add($"'{name}' is unknown");
                }
                else if (definition.BaseType != baseType)
                {
                    ignored.Add($"'{definition.Name}' is a {definition.BaseType} special");
                }
                else if (!options.Contains(definition))
                {
                    options.Add(definition);
                }
            }

            if (ignored.Count > 0)
            {
                Issues[$"{baseType}SpecialBases"] =
                    $"Ignored entries in {baseType}SpecialBases: {string.Join(", ", ignored)}.";
            }

            return options;
        }
    }
}