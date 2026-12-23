using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    public static class BonusBases
    {
        /// <summary>
        /// The bases whose bonuses are in effect: the retained ones of the winner during a ceasefire
        /// (requirement 0013), otherwise all bases.
        /// </summary>
        public static Dictionary<string, List<CaptureBaseData>> Get(
            IGameStateAccessorProvider gameState
        ) {
            var round = gameState.GetRoundState();
            if (round == null || round.CeasefireEndUtcTicks == 0)
            {
                return gameState.GetAllBasesPerPlanet();
            }

            return new Dictionary<string, List<CaptureBaseData>>
            {
                { "", round.RetainedBonusBases ?? new List<CaptureBaseData>() }
            };
        }
    }
}