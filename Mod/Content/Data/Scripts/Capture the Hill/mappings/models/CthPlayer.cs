using System;
using System.Collections.Generic;
using VRage.Game.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthPlayer
    {
        public ulong SteamUserId { get; set; }
        public long IdentityId { get; set; }

        // Null if the balance cannot be read
        public Func<long?> GetBalance { get; set; }

        public static CthPlayer FromIMyPlayer(
            IMyPlayer player
        ) {
            return new CthPlayer
            {
                SteamUserId = player.SteamUserId,
                IdentityId = player.IdentityId,
                GetBalance = () =>
                {
                    long balance;
                    return player.TryGetBalanceInfo(out balance) ? balance : (long?)null;
                }
            };
        }

        public static List<CthPlayer> FromIMyPlayers(
            List<IMyPlayer> players
        ) {
            var cthPlayers = new List<CthPlayer>();
            foreach (var player in players)
            {
                cthPlayers.Add(FromIMyPlayer(player));
            }

            return cthPlayers;
        }
    }
}