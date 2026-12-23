using System;
using System.Collections.Generic;
using System.Globalization;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    /// <summary>
    /// Validated view on the round settings (requirement 0013). Invalid values are treated as zero and reported
    /// through <see cref="Issues"/>.
    /// </summary>
    public class RoundSettings
    {
        public const long DefaultPrizeCredits = 2000000;
        public const double DefaultCeasefireMinutes = 30;
        private const double MaximumCeasefireMinutes = 525600;

        public long PrizeCredits { get; }
        public TimeSpan CeasefireDuration { get; }
        public Dictionary<string, string> Issues { get; } = new Dictionary<string, string>();

        public RoundSettings(
            ModConfiguration configuration
        ) {
            PrizeCredits = ResolvePrize(configuration.RoundPrizeCredits);
            CeasefireDuration = TimeSpan.FromMinutes(ResolveMinutes(configuration.CeasefireDurationMinutes));
        }

        private long ResolvePrize(
            string configured
        ) {
            if (string.IsNullOrWhiteSpace(configured))
            {
                return DefaultPrizeCredits;
            }

            long value;
            if (long.TryParse(configured.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
                value >= 0)
            {
                return value;
            }

            Issues[nameof(ModConfiguration.RoundPrizeCredits)] =
                $"Invalid RoundPrizeCredits '{configured}' (allowed: whole number of 0 or more); using 0.";
            return 0;
        }

        private double ResolveMinutes(
            string configured
        ) {
            if (string.IsNullOrWhiteSpace(configured))
            {
                return DefaultCeasefireMinutes;
            }

            double value;
            if (double.TryParse(configured.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                value >= 0 && value <= MaximumCeasefireMinutes)
            {
                return value;
            }

            Issues[nameof(ModConfiguration.CeasefireDurationMinutes)] =
                $"Invalid CeasefireDurationMinutes '{configured}' (allowed: 0-{MaximumCeasefireMinutes}); using 0.";
            return 0;
        }
    }
}