using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using Sandbox.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    public class GameStateAccessor : IGameStateAccessorProvider
    {
        public const int MaxEvents = 50;
        private const string SaveFileName = "CaptureTheHillGameState.bin";

        private GameStateStore _instance;

        public bool HasLoadFailed { get; private set; }

        public GameStateAccessor(
            GameStateStore instance = null
        ) {
            _instance = instance;
        }

        public void AddBaseToPlanet(
            CaptureBaseData baseData
        ) {
            if (_instance == null)
            {
                CthLogger.Error(
                    $"GameStateAccessor: _instance is null in AddBaseToPlanet. Cannot add base {baseData.BaseName}");
                return;
            }

            if (!_instance.BasesPerPlanet.ContainsKey(baseData.PlanetName))
            {
                _instance.BasesPerPlanet[baseData.PlanetName] = new List<CaptureBaseData>();
            }

            _instance.BasesPerPlanet[baseData.PlanetName].Add(baseData);
        }

        public void RemoveBasesOfPlanet(
            string planetName
        ) {
            _instance?.BasesPerPlanet.Remove(planetName);
        }

        public void GetBaseDataByBaseName(
            string baseName,
            ref CaptureBaseData outBaseData
        ) {
            if (_instance == null)
            {
                return;
            }

            foreach (var planetBases in _instance.BasesPerPlanet.Values)
            {
                var baseData = planetBases.Find(b => b.BaseName == baseName);
                if (baseData != null)
                {
                    outBaseData = baseData;
                }
            }
        }

        public Dictionary<string, List<CaptureBaseData>> GetAllBasesPerPlanet() {
            if (_instance == null)
            {
                CthLogger.Error("GameStateAccessor: _instance is null in GetAllBasesPerPlanet");
                return new Dictionary<string, List<CaptureBaseData>>();
            }
            else
            {
                return _instance.BasesPerPlanet;
            }
        }

        public void AddPointsToFaction(
            long factionId,
            int points,
            ModConfiguration configuration
        ) {
            if (_instance == null)
            {
                CthLogger.Error(
                    $"GameStateAccessor: _instance is null in AddPointsToFaction. Cannot add points to faction {factionId}");
                return;
            }

            if (!_instance.PointsPerFaction.ContainsKey(factionId))
            {
                _instance.PointsPerFaction[factionId] = 0;
            }

            // Not capped at the win threshold: the highest total decides between factions reaching it together.
            _instance.PointsPerFaction[factionId] =
                (int)Math.Min(int.MaxValue, (long)_instance.PointsPerFaction[factionId] + points);
        }

        public int GetPointsForFaction(
            long factionId
        ) {
            if (_instance.PointsPerFaction.ContainsKey(factionId))
            {
                return _instance.PointsPerFaction[factionId];
            }

            return 0;
        }

        public Dictionary<long, int> GetPointsPerFaction() {
            return _instance.PointsPerFaction;
        }

        public void AddPlayerToBaseDiscovery(
            string baseName,
            long playerId
        ) {
            CthLogger.Debug($"Adding player {playerId} to base discovery for {baseName}");
            if (!_instance.BasePlayerDiscovered.ContainsKey(baseName))
            {
                _instance.BasePlayerDiscovered[baseName] = new List<long>();
            }

            if (!_instance.BasePlayerDiscovered[baseName].Contains(playerId))
            {
                _instance.BasePlayerDiscovered[baseName].Add(playerId);
            }
        }

        public void AddPlayersToBaseDiscovery(
            string baseName,
            List<long> playerIds
        ) {
            foreach (var playerId in playerIds)
            {
                AddPlayerToBaseDiscovery(baseName, playerId);
            }
        }

        public List<long> GetPlayersWhoDiscoveredBase(
            string baseName
        ) {
            if (_instance.BasePlayerDiscovered.ContainsKey(baseName))
            {
                return _instance.BasePlayerDiscovered[baseName];
            }

            return new List<long>();
        }

        public Dictionary<string, List<string>> GetPlanetLinks() {
            if (_instance == null)
            {
                CthLogger.Error("GameStateAccessor: _instance is null in GetPlanetLinks");
                return new Dictionary<string, List<string>>();
            }

            // Saves from before requirement 0010 deserialize without links
            return _instance.PlanetLinks ?? (_instance.PlanetLinks = new Dictionary<string, List<string>>());
        }

        public RoundState GetRoundState() {
            if (_instance == null)
            {
                CthLogger.Error("GameStateAccessor: _instance is null in GetRoundState");
                return new RoundState();
            }

            // Protobuf leaves empty collections of older saves unset
            var round = _instance.Round ?? (_instance.Round = new RoundState());
            if (round.RetainedBonusBases == null)
            {
                round.RetainedBonusBases = new List<CaptureBaseData>();
            }

            if (round.PendingPrizeShares == null)
            {
                round.PendingPrizeShares = new Dictionary<long, long>();
            }

            return round;
        }

        public bool AddEvent(
            GameEvent gameEvent
        ) {
            if (_instance == null)
            {
                CthLogger.Error($"GameStateAccessor: _instance is null in AddEvent. Cannot add event {gameEvent.Text}");
                return false;
            }

            var events = GetEvents();
            events.Add(gameEvent);
            if (events.Count > MaxEvents)
            {
                events.RemoveRange(0, events.Count - MaxEvents);
            }

            return true;
        }

        public List<GameEvent> GetEvents() {
            if (_instance == null)
            {
                CthLogger.Error("GameStateAccessor: _instance is null in GetEvents");
                return new List<GameEvent>();
            }

            return _instance.Events ?? (_instance.Events = new List<GameEvent>());
        }

        public void ClearBaseDiscoveries() {
            _instance?.BasePlayerDiscovered.Clear();
        }

        public long GetWinnerFactionId() {
            if (_instance == null)
            {
                CthLogger.Error("GameStateAccessor: _instance is null in GetWinnerFactionId");
                return 0;
            }

            return _instance.WinnerFactionId;
        }

        public void SetWinnerFactionId(
            long factionId
        ) {
            if (_instance == null)
            {
                CthLogger.Error("GameStateAccessor: _instance is null in SetWinnerFactionId");
                return;
            }

            _instance.WinnerFactionId = factionId;
        }

        public void SaveState() {
            CthLogger.Info("Saving game state...");
            if (_instance == null)
            {
                CthLogger.Warning("No game state to save, _instance is null. Creating new instance.");
                _instance = new GameStateStore();
            }

            using (var writer =
                   MyAPIGateway.Utilities.WriteBinaryFileInWorldStorage(SaveFileName, typeof(GameStateStore)))
            {
                var bytes = MyAPIGateway.Utilities.SerializeToBinary(_instance);
                writer.Write(bytes);
                writer.Flush();
            }

            LogCurrentStateToDebug();
            CthLogger.Info($"Game state saved to {SaveFileName}");
        }

        public void LoadState() {
            CthLogger.Info("Loading game state...");
            HasLoadFailed = false;
            try
            {
                if (MyAPIGateway.Utilities.FileExistsInWorldStorage(SaveFileName, typeof(GameStateStore)))
                {
                    using (var reader =
                           MyAPIGateway.Utilities.ReadBinaryFileInWorldStorage(SaveFileName, typeof(GameStateStore)))
                    {
                        var bytes = reader.ReadBytes((int)reader.BaseStream.Length);
                        _instance = MyAPIGateway.Utilities.SerializeFromBinary<GameStateStore>(bytes);
                        if (_instance == null)
                        {
                            CthLogger.Warning(
                                $"Failed to load game state from {SaveFileName}, initializing new state.");
                            _instance = new GameStateStore();
                            HasLoadFailed = true;
                        }
                        else
                        {
                            CthLogger.Info($"Game state loaded successfully from {SaveFileName}");
                        }
                    }
                }
                else
                {
                    _instance = new GameStateStore();
                    CthLogger.Info("No existing game state found. Initialized new state.");
                }
            }
            catch (Exception e)
            {
                _instance = new GameStateStore();
                HasLoadFailed = true;
                CthLogger.Error($"Error loading game state: {e.Message}");
                CthLogger.Error(e.StackTrace);
            }

            LogCurrentStateToDebug();
        }

        private void LogCurrentStateToDebug() {
            CthLogger.Debug("Current game state");
            if (_instance == null)
            {
                CthLogger.Debug("_instance is null");
                return;
            }

            CthLogger.Debug($"BasesPerPlanet Keys: {string.Join(", ", _instance.BasesPerPlanet.Keys.ToList())}");
            foreach (var planet in _instance.BasesPerPlanet.Keys)
            {
                CthLogger.Debug(
                    $"Bases for planet {planet}: {string.Join(", ", _instance.BasesPerPlanet[planet].Select(b => b.BaseName).ToList())}");
            }

            CthLogger.Debug(
                $"PointsPerFaction: {string.Join(", ", _instance.PointsPerFaction.Select(kv => kv.Key + "=" + kv.Value).ToList())}");

            CthLogger.Debug(
                $"BasePlayerDiscovered Keys: {string.Join(", ", _instance.BasePlayerDiscovered.Keys.ToList())}");
            foreach (var baseName in _instance.BasePlayerDiscovered.Keys)
            {
                CthLogger.Debug(
                    $"Players who discovered base {baseName}: {string.Join(", ", _instance.BasePlayerDiscovered[baseName].ToList())}");
            }
        }
    }
}