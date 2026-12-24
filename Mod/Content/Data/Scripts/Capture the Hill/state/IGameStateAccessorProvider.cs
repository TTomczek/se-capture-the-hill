using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    public interface IGameStateAccessorProvider
    {
        void AddBaseToPlanet(
            CaptureBaseData baseData
        );

        void RemoveBasesOfPlanet(
            string planetName
        );

        void GetBaseDataByBaseName(
            string baseName,
            ref CaptureBaseData outBaseData
        );

        Dictionary<string, List<CaptureBaseData>> GetAllBasesPerPlanet();

        void AddPointsToFaction(
            long factionId,
            int points,
            ModConfiguration configuration
        );

        int GetPointsForFaction(
            long factionId
        );

        Dictionary<long, int> GetPointsPerFaction();

        void AddPlayerToBaseDiscovery(
            string baseName,
            long playerId
        );

        void AddPlayersToBaseDiscovery(
            string baseName,
            List<long> playerIds
        );

        List<long> GetPlayersWhoDiscoveredBase(
            string baseName
        );

        Dictionary<string, List<string>> GetPlanetLinks();

        RoundState GetRoundState();

        /// <summary>Appends to the event history, discarding the oldest events beyond the limit.</summary>
        /// <returns>False if the event could not be stored.</returns>
        bool AddEvent(
            GameEvent gameEvent
        );

        /// <summary>The event history, oldest first.</summary>
        List<GameEvent> GetEvents();

        void ClearBaseDiscoveries();

        long GetWinnerFactionId();

        void SetWinnerFactionId(
            long factionId
        );

        /// <summary>True if the saved state could not be read and was replaced by an empty one.</summary>
        bool HasLoadFailed { get; }

        void SaveState();
        void LoadState();
    }
}