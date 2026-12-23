using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using Sandbox.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    public class ModConfiguration
    {
        private static readonly string ConfigFileName = "CaptureTheHillConfig.xml";
        private static readonly object ConfigurationLock = new object();

        private static readonly string[] ScoringSettingNames =
        {
            nameof(SmallPlanetPluralityPointsPerMinute),
            nameof(SmallPlanetFullControlPointsPerMinute),
            nameof(MediumPlanetPluralityPointsPerMinute),
            nameof(MediumPlanetFullControlPointsPerMinute),
            nameof(LargePlanetPluralityPointsPerMinute),
            nameof(LargePlanetFullControlPointsPerMinute),
            nameof(ExtraLargePlanetPluralityPointsPerMinute),
            nameof(ExtraLargePlanetFullControlPointsPerMinute)
        };

        private static ModConfiguration _instance;
        private static bool _isLoaded;

        internal HashSet<string> MissingScoringSettings { get; private set; } =
            new HashSet<string>(StringComparer.Ordinal);

        public int GroundBaseCaptureTimeInSeconds = 600;
        public int AtmosphereBaseCaptureTimeInSeconds = 600;
        public int SpaceBaseCaptureTimeInSeconds = 600;

        public int GroundBaseCaptureRadius = 150;
        public int AtmosphereBaseCaptureRadius = 250;
        public int SpaceBaseCaptureRadius = 250;

        public int GroundBaseDiscoveryRadius = 10000;
        public int AtmosphereBaseDiscoveryRadius = 10000;
        public int SpaceBaseDiscoveryRadius = 15000;

        public int PointsForFactionToWin = 2500;

        // Text so that an invalid value can be reported instead of failing the whole configuration load.
        public string RoundPrizeCredits = "2000000";
        public string CeasefireDurationMinutes = "30";

        public int SmallPlanetPluralityPointsPerMinute = 1;
        public int SmallPlanetFullControlPointsPerMinute = 5;
        public int MediumPlanetPluralityPointsPerMinute = 2;
        public int MediumPlanetFullControlPointsPerMinute = 10;
        public int LargePlanetPluralityPointsPerMinute = 3;
        public int LargePlanetFullControlPointsPerMinute = 15;
        public int ExtraLargePlanetPluralityPointsPerMinute = 4;
        public int ExtraLargePlanetFullControlPointsPerMinute = 20;

        public PlanetCategoryConfiguration SmallPlanet =
            PlanetCategoryConfiguration.CreateDefault(PlanetSizeCategory.Small);

        public PlanetCategoryConfiguration MediumPlanet =
            PlanetCategoryConfiguration.CreateDefault(PlanetSizeCategory.Medium);

        public PlanetCategoryConfiguration LargePlanet =
            PlanetCategoryConfiguration.CreateDefault(PlanetSizeCategory.Large);

        public PlanetCategoryConfiguration ExtraLargePlanet =
            PlanetCategoryConfiguration.CreateDefault(PlanetSizeCategory.ExtraLarge);

        // Text so that an invalid value can be reported instead of failing the whole configuration load.
        public string GroundSpecialBaseProbabilityPercent = "30";
        public string AtmosphereSpecialBaseProbabilityPercent = "30";
        public string SpaceSpecialBaseProbabilityPercent = "30";

        // Names of the special bases that may spawn; all specials of the type if not set.
        public List<string> GroundSpecialBases;
        public List<string> AtmosphereSpecialBases;
        public List<string> SpaceSpecialBases;

        public bool BroadcastBaseDiscoveryToFaction = true;

        public int DominanceStrengthSmallGrid = 1;
        public int DominanceStrengthLargeGrid = 2;

        public bool EnableDebugLogging = false;

        public ModConfiguration() {
        }

        public ModConfiguration(
            int groundBaseCaptureTimeInSeconds = 600,
            int atmosphereBaseCaptureTimeInSeconds = 600,
            int spaceBaseCaptureTimeInSeconds = 600,
            int groundBaseCaptureRadius = 150,
            int atmosphereBaseCaptureRadius = 250,
            int spaceBaseCaptureRadius = 250,
            int groundBaseDiscoveryRadius = 10000,
            int atmosphereBaseDiscoveryRadius = 10000,
            int spaceBaseDiscoveryRadius = 15000,
            int pointsForFactionToWin = 2500,
            bool broadcastBaseDiscoveryToFaction = true,
            int dominanceStrengthSmallGrid = 1,
            int dominanceStrengthLargeGrid = 2,
            bool enableDebugLogging = false,
            int smallPlanetPluralityPointsPerMinute = 1,
            int smallPlanetFullControlPointsPerMinute = 5,
            int mediumPlanetPluralityPointsPerMinute = 2,
            int mediumPlanetFullControlPointsPerMinute = 10,
            int largePlanetPluralityPointsPerMinute = 3,
            int largePlanetFullControlPointsPerMinute = 15,
            int extraLargePlanetPluralityPointsPerMinute = 4,
            int extraLargePlanetFullControlPointsPerMinute = 20
        ) {
            GroundBaseCaptureTimeInSeconds = groundBaseCaptureTimeInSeconds;
            AtmosphereBaseCaptureTimeInSeconds = atmosphereBaseCaptureTimeInSeconds;
            SpaceBaseCaptureTimeInSeconds = spaceBaseCaptureTimeInSeconds;
            GroundBaseCaptureRadius = groundBaseCaptureRadius;
            AtmosphereBaseCaptureRadius = atmosphereBaseCaptureRadius;
            SpaceBaseCaptureRadius = spaceBaseCaptureRadius;
            GroundBaseDiscoveryRadius = groundBaseDiscoveryRadius;
            AtmosphereBaseDiscoveryRadius = atmosphereBaseDiscoveryRadius;
            SpaceBaseDiscoveryRadius = spaceBaseDiscoveryRadius;
            PointsForFactionToWin = pointsForFactionToWin;
            SmallPlanetPluralityPointsPerMinute = smallPlanetPluralityPointsPerMinute;
            SmallPlanetFullControlPointsPerMinute = smallPlanetFullControlPointsPerMinute;
            MediumPlanetPluralityPointsPerMinute = mediumPlanetPluralityPointsPerMinute;
            MediumPlanetFullControlPointsPerMinute = mediumPlanetFullControlPointsPerMinute;
            LargePlanetPluralityPointsPerMinute = largePlanetPluralityPointsPerMinute;
            LargePlanetFullControlPointsPerMinute = largePlanetFullControlPointsPerMinute;
            ExtraLargePlanetPluralityPointsPerMinute = extraLargePlanetPluralityPointsPerMinute;
            ExtraLargePlanetFullControlPointsPerMinute = extraLargePlanetFullControlPointsPerMinute;
            BroadcastBaseDiscoveryToFaction = broadcastBaseDiscoveryToFaction;
            DominanceStrengthSmallGrid = dominanceStrengthSmallGrid;
            DominanceStrengthLargeGrid = dominanceStrengthLargeGrid;
            EnableDebugLogging = enableDebugLogging;
        }

        public static void LoadConfiguration(
            bool forceReload = false
        ) {
            CthLogger.Info("Loading configuration...");
            lock (ConfigurationLock)
            {
                if (_isLoaded && !forceReload)
                {
                    CthLogger.Info("Mod configuration already loaded, skipping reload.");
                    return;
                }

                ModConfiguration configuration;
                try
                {
                    if (!MyAPIGateway.Utilities.FileExistsInWorldStorage(ConfigFileName, typeof(ModConfiguration)))
                    {
                        CthLogger.Warning("Mod configuration file not found, creating default configuration.");
                        configuration = new ModConfiguration();
                    }
                    else
                    {
                        using (var textReader =
                               MyAPIGateway.Utilities.ReadFileInWorldStorage(ConfigFileName, typeof(ModConfiguration)))
                        {
                            var xml = textReader.ReadToEnd();
                            if (string.IsNullOrEmpty(xml))
                            {
                                CthLogger.Warning("Mod configuration file is empty, creating default configuration.");
                                configuration = new ModConfiguration();
                            }
                            else
                            {
                                configuration = MyAPIGateway.Utilities.SerializeFromXML<ModConfiguration>(xml)
                                                ?? new ModConfiguration();
                                configuration.MissingScoringSettings = FindMissingScoringSettings(xml);
                                CthLogger.Info("Mod configuration loaded successfully.");
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    CthLogger.Error("Error loading mod configuration: " + e.Message);
                    CthLogger.Error(e.StackTrace);
                    CthLogger.Error("Creating default configuration.");
                    configuration = new ModConfiguration();
                }

                _instance = configuration;
                _isLoaded = true;
            }
        }

        private static HashSet<string> FindMissingScoringSettings(
            string xml
        ) {
            return new HashSet<string>(ScoringSettingNames.Where(name =>
                    xml.IndexOf("<" + name + ">", StringComparison.Ordinal) < 0),
                StringComparer.Ordinal);
        }

        public static bool TryGetLoaded(
            out ModConfiguration configuration
        ) {
            lock (ConfigurationLock)
            {
                configuration = _instance;
                return _isLoaded && configuration != null;
            }
        }

        public static void ResetConfiguration() {
            lock (ConfigurationLock)
            {
                _instance = null;
                _isLoaded = false;
            }
        }

        public static void SaveConfiguration() {
            CthLogger.Info("Saving configuration...");
            try
            {
                ModConfiguration configuration;
                if (!TryGetLoaded(out configuration))
                {
                    CthLogger.Warning("No instance of ModConfiguration to save, creating new instance.");
                    configuration = new ModConfiguration();
                }

                using (var writer =
                       MyAPIGateway.Utilities.WriteFileInWorldStorage(ConfigFileName, typeof(ModConfiguration)))
                {
                    writer.Write(MyAPIGateway.Utilities.SerializeToXML(configuration));
                    CthLogger.Info("Mod configuration saved successfully.");
                }
            }
            catch (Exception e)
            {
                CthLogger.Error("Error saving mod configuration: " + e.Message);
                CthLogger.Error(e.StackTrace);
            }
        }
    }
}