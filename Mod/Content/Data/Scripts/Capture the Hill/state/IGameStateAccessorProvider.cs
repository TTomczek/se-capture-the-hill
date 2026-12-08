using System.Collections.Generic;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    public interface IGameStateAccessorProvider
    {
        void AddBaseToPlanet(CaptureBaseData baseData);
        void RemoveBasesOfPlanet(string planetName);
        void GetBaseDataByBaseName(string baseName, ref CaptureBaseData outBaseData);
        Dictionary<string, List<CaptureBaseData>> GetAllBasesPerPlanet();
        void AddPointsToFaction(long factionId, int points);
        int GetPointsForFaction(long factionId);
        Dictionary<long, int> GetPointsPerFaction();
        void AddPlayerToBaseDiscovery(string baseName, long playerId);
        void AddPlayersToBaseDiscovery(string baseName, List<long> playerIds);
        List<long> GetPlayersWhoDiscoveredBase(string baseName);
        long GetWinnerFactionId();
        void SetWinnerFactionId(long factionId);
        void SaveState();
        void LoadState();
    }
}