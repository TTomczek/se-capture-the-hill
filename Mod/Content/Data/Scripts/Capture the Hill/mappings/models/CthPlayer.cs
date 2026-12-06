using System.Collections.Generic;
using VRage.Game.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthPlayer
    {
        public ulong SteamUserId { get; set; }

        public static CthPlayer FromIMyPlayer(IMyPlayer player)
        {
            return new CthPlayer
            {
                SteamUserId = player.SteamUserId
            };
        }

        public static List<CthPlayer> FromIMyPlayers(List<IMyPlayer> players)
        {
            var cthPlayers = new List<CthPlayer>();
            foreach (var player in players)
            {
                cthPlayers.Add(FromIMyPlayer(player));
            }

            return cthPlayers;
        }
    }
}