using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    /// <summary>Bonuses every faction currently gets from the special bases it owns.</summary>
    public class FactionBonuses
    {
        private const double MinimumFactor = 0.01;

        private readonly Dictionary<long, Dictionary<SpecialBonusType, double>> _bonuses =
            new Dictionary<long, Dictionary<SpecialBonusType, double>>();

        public static FactionBonuses FromBases(
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet
        ) {
            var result = new FactionBonuses();
            if (basesPerPlanet == null)
            {
                return result;
            }

            foreach (var captureBase in basesPerPlanet.Values.Where(bases => bases != null).SelectMany(bases => bases))
            {
                if (captureBase == null || captureBase.CurrentOwningFaction == 0)
                {
                    continue;
                }

                var special = SpecialBaseCatalog.Find(captureBase.SpecialBase);
                if (special != null)
                {
                    result.Add(captureBase.CurrentOwningFaction, special.BonusType, special.Bonus);
                }
            }

            return result;
        }

        private void Add(
            long factionId,
            SpecialBonusType type,
            double bonus
        ) {
            Dictionary<SpecialBonusType, double> factionBonuses;
            if (!_bonuses.TryGetValue(factionId, out factionBonuses))
            {
                factionBonuses = new Dictionary<SpecialBonusType, double>();
                _bonuses[factionId] = factionBonuses;
            }

            double current;
            factionBonuses.TryGetValue(type, out current);
            factionBonuses[type] = current + bonus;
        }

        public double Get(
            long factionId,
            SpecialBonusType type
        ) {
            Dictionary<SpecialBonusType, double> factionBonuses;
            double bonus = 0;
            if (_bonuses.TryGetValue(factionId, out factionBonuses))
            {
                factionBonuses.TryGetValue(type, out bonus);
            }

            return bonus;
        }

        /// <summary>Multiplier for the boosted value; reductions are below 1.</summary>
        public float GetFactor(
            long factionId,
            SpecialBonusType type
        ) {
            var bonus = Get(factionId, type);
            // Never 0, a composed value could not be restored from it
            return IsReduction(type) ? (float)Math.Max(MinimumFactor, 1 - bonus) : (float)(1 + bonus);
        }

        public static bool IsReduction(
            SpecialBonusType type
        ) {
            return type == SpecialBonusType.TradePrices || type == SpecialBonusType.CaptureProgressLoss ||
                   type == SpecialBonusType.AtmosphericAndHydrogenThrusterConsumption ||
                   type == SpecialBonusType.IonThrusterConsumption;
        }

        public bool HasBlockBonus() {
            return _bonuses.Values.Any(factionBonuses => factionBonuses.Keys.Any(type =>
                type != SpecialBonusType.TradePrices && type != SpecialBonusType.CaptureProgressLoss));
        }

        public string Describe() {
            if (_bonuses.Count == 0)
            {
                return "none";
            }

            return string.Join(", ", _bonuses.OrderBy(faction => faction.Key).SelectMany(faction =>
                faction.Value.OrderBy(bonus => bonus.Key).Select(bonus =>
                    $"faction {faction.Key}: {bonus.Key} {Math.Round(bonus.Value * 100)}%")).ToArray());
        }
    }
}