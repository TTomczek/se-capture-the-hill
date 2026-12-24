using System.Collections.Generic;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    [ProtoContract]
    public class GameStateStore
    {
        // Dictionary containing all bases per planet
        [ProtoMember(1)] public Dictionary<string, List<CaptureBaseData>> BasesPerPlanet =
            new Dictionary<string, List<CaptureBaseData>>();

        // Dictionary containing points per faction
        [ProtoMember(2)] public Dictionary<long, int> PointsPerFaction = new Dictionary<long, int>();

        // Dictionary containing the players that discovered a base
        [ProtoMember(3)]
        public Dictionary<string, List<long>> BasePlayerDiscovered = new Dictionary<string, List<long>>();

        // Faction ID of the current winner faction
        [ProtoMember(4)] public long WinnerFactionId = 0;

        // Interplanetary links: source planet name -> destination planet names (requirement 0010)
        [ProtoMember(5)] public Dictionary<string, List<string>> PlanetLinks =
            new Dictionary<string, List<string>>();

        [ProtoMember(6)] public RoundState Round = new RoundState();

        // Gameplay event history, oldest first (requirement 0017)
        [ProtoMember(7)] public List<GameEvent> Events = new List<GameEvent>();
    }
}