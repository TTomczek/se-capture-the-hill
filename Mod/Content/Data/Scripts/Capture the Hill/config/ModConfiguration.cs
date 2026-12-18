using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using Sandbox.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config
{
    public class ModConfiguration
    {
        private static readonly string ConfigFileName = "CaptureTheHillConfig.xml";
        private static readonly object ConfigurationLock = new object();
        private static ModConfiguration _instance;
        private static bool _isLoaded;

        public int GroundBaseCaptureTimeInSeconds = 600;
        public int AtmosphereBaseCaptureTimeInSeconds = 600;
        public int SpaceBaseCaptureTimeInSeconds = 600;

        public int GroundBaseCaptureRadius = 150;
        public int AtmosphereBaseCaptureRadius = 250;
        public int SpaceBaseCaptureRadius = 250;

        public int GroundBaseDiscoveryRadius = 10000;
        public int AtmosphereBaseDiscoveryRadius = 10000;
        public int SpaceBaseDiscoveryRadius = 15000;

        // Not yet implemented
        public bool CanCaptureFriendlyBases = false;

        // Not yet implemented
        public bool CanCaptureAlreadyClaimedBases = true;

        // Not yet implemented
        public bool CanCaptureBasesFromAlreadyCapturedPlanet = true;

        public int PointsForFactionToWin = 2500;

        public int PointsForPlanetDominance = 1;
        public int PointsPerOwnedPlanet = 5;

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
            bool canCaptureFriendlyBases = false,
            bool canCaptureAlreadyClaimedBases = true,
            bool canCaptureBasesFromAlreadyCapturedPlanet = true,
            int pointsForFactionToWin = 2500,
            int pointsForPlanetDominance = 1,
            int pointsPerOwnedPlanet = 5,
            bool broadcastBaseDiscoveryToFaction = true,
            int dominanceStrengthSmallGrid = 1,
            int dominanceStrengthLargeGrid = 2,
            bool enableDebugLogging = false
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
            CanCaptureFriendlyBases = canCaptureFriendlyBases;
            CanCaptureAlreadyClaimedBases = canCaptureAlreadyClaimedBases;
            CanCaptureBasesFromAlreadyCapturedPlanet = canCaptureBasesFromAlreadyCapturedPlanet;
            PointsForFactionToWin = pointsForFactionToWin;
            PointsForPlanetDominance = pointsForPlanetDominance;
            PointsPerOwnedPlanet = pointsPerOwnedPlanet;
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