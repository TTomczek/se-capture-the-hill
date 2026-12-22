using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    public enum BonusReportStatus
    {
        Unavailable = 0,
        NoFaction = 1,
        Ok = 2
    }

    /// <summary>The special base bonuses of one faction as shown to players (requirement 0015).</summary>
    [ProtoContract]
    public class BonusReport : IOwnerReport
    {
        public const string NoActiveBonusesText = "No active bonuses";
        public const string JoinFactionText = "Join a faction";
        public const string UnavailableText = "Bonuses unavailable";

        [ProtoMember(1)] public long OwnerIdentityId;
        [ProtoMember(2)] public BonusReportStatus Status;

        // Deserializes as null when empty.
        [ProtoMember(3)] public List<string> Rows;

        long IOwnerReport.OwnerIdentityId => OwnerIdentityId;

        public IList<string> GetDisplayRows() {
            switch (Status)
            {
                case BonusReportStatus.NoFaction:
                    return new[] { JoinFactionText };
                case BonusReportStatus.Ok:
                    return Rows == null || Rows.Count == 0 ? (IList<string>)new[] { NoActiveBonusesText } : Rows;
                default:
                    return new[] { UnavailableText };
            }
        }

        public static BonusReport ForFaction(
            long factionId,
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet
        ) {
            if (basesPerPlanet == null)
            {
                return new BonusReport { Status = BonusReportStatus.Unavailable };
            }

            var rows = new List<string>();
            var activeBases = basesPerPlanet.Values.Where(bases => bases != null).SelectMany(bases => bases)
                .Where(b => b != null && factionId != 0 && b.CurrentOwningFaction == factionId &&
                            SpecialBaseCatalog.Find(b.SpecialBase) != null)
                .OrderBy(b => b.BaseDisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var captureBase in activeBases)
            {
                var special = SpecialBaseCatalog.Find(captureBase.SpecialBase);
                var sign = FactionBonuses.IsReduction(special.BonusType) ? -1 : 1;
                rows.Add(captureBase.BaseDisplayName);
                rows.Add(EffectRow(special.BonusType, sign * special.Bonus));
            }

            if (activeBases.Count > 0)
            {
                var bonuses = FactionBonuses.FromBases(basesPerPlanet);
                rows.Add("Total");
                foreach (var type in activeBases.Select(b => SpecialBaseCatalog.Find(b.SpecialBase).BonusType)
                             .Distinct().OrderBy(type => type))
                {
                    rows.Add(EffectRow(type, bonuses.GetFactor(factionId, type) - 1.0));
                }
            }

            return new BonusReport { Status = BonusReportStatus.Ok, Rows = rows };
        }

        private static string EffectRow(
            SpecialBonusType type,
            double change
        ) {
            var percent = Math.Round(change * 100, 1);
            return $"  {percent.ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture)}% {GetEffectName(type)}";
        }

        private static string GetEffectName(
            SpecialBonusType type
        ) {
            switch (type)
            {
                case SpecialBonusType.HydrogenEnginePower:
                    return "hydrogen engine power";
                case SpecialBonusType.MinedResources:
                    return "mined resources";
                case SpecialBonusType.RefineryYield:
                    return "refinery yield";
                case SpecialBonusType.WindTurbinePower:
                    return "wind turbine power";
                case SpecialBonusType.TradePrices:
                    return "service prices";
                case SpecialBonusType.CaptureProgressLoss:
                    return "capture progress loss";
                case SpecialBonusType.SolarPanelPower:
                    return "solar panel power";
                case SpecialBonusType.AtmosphericAndHydrogenThrusterConsumption:
                    return "atmo/hydrogen thruster consumption";
                case SpecialBonusType.IonThrusterConsumption:
                    return "ion thruster consumption";
                default:
                    return type.ToString();
            }
        }
    }
}