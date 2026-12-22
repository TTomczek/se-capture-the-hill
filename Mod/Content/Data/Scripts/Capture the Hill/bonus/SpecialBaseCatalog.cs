using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    public sealed class SpecialBaseDefinition
    {
        public SpecialBaseType Type { get; private set; }
        public string Name { get; private set; }
        public CaptureBaseType BaseType { get; private set; }
        public SpecialBaseCategory Category { get; private set; }
        public SpecialBonusType BonusType { get; private set; }

        /// <summary>Bonus as a fraction, e.g. 0.05 for 5%.</summary>
        public double Bonus { get; private set; }

        public string PrefabSubtypeId { get; private set; }

        public SpecialBaseDefinition(
            SpecialBaseType type,
            string name,
            CaptureBaseType baseType,
            SpecialBaseCategory category,
            SpecialBonusType bonusType,
            double bonus,
            string prefabSubtypeId
        ) {
            Type = type;
            Name = name;
            BaseType = baseType;
            Category = category;
            BonusType = bonusType;
            Bonus = bonus;
            PrefabSubtypeId = prefabSubtypeId;
        }
    }

    public static class SpecialBaseCatalog
    {
        public static readonly IList<SpecialBaseDefinition> All = new List<SpecialBaseDefinition>
        {
            new SpecialBaseDefinition(SpecialBaseType.GeothermalPowerPlant, "Geothermal Power Plant",
                CaptureBaseType.Ground, SpecialBaseCategory.Production, SpecialBonusType.HydrogenEnginePower, 0.05,
                "cth-capture-base-ground-geothermal-power-plant"),
            new SpecialBaseDefinition(SpecialBaseType.MineralMine, "Mineral Mine",
                CaptureBaseType.Ground, SpecialBaseCategory.Production, SpecialBonusType.MinedResources, 0.05,
                "cth-capture-base-ground-mineral-mine"),
            new SpecialBaseDefinition(SpecialBaseType.ResourceProcessingPlanet, "Resource Processing Planet",
                CaptureBaseType.Ground, SpecialBaseCategory.Production, SpecialBonusType.RefineryYield, 0.05,
                "cth-capture-base-ground-resource-processing-planet"),
            new SpecialBaseDefinition(SpecialBaseType.AtmosphericLaboratory, "Atmospheric Laboratory",
                CaptureBaseType.Atmosphere, SpecialBaseCategory.Science, SpecialBonusType.WindTurbinePower, 0.05,
                "cth-capture-base-atmo-atmospheric-laboratory"),
            new SpecialBaseDefinition(SpecialBaseType.PlanetaryTradeHub, "Planetary Trade Hub",
                CaptureBaseType.Atmosphere, SpecialBaseCategory.Economical, SpecialBonusType.TradePrices, 0.05,
                "cth-capture-base-atmo-planetary-trade-hub"),
            new SpecialBaseDefinition(SpecialBaseType.PlanetaryDefenseStation, "Planetary Defense Station",
                CaptureBaseType.Atmosphere, SpecialBaseCategory.Military, SpecialBonusType.CaptureProgressLoss, 0.10,
                "cth-capture-base-atmo-planetary-defense-station"),
            new SpecialBaseDefinition(SpecialBaseType.SolarFarm, "Solar Farm",
                CaptureBaseType.Space, SpecialBaseCategory.Production, SpecialBonusType.SolarPanelPower, 0.05,
                "cth-capture-base-space-solar-farm"),
            new SpecialBaseDefinition(SpecialBaseType.OrbitalElevator, "Orbital Elevator",
                CaptureBaseType.Space, SpecialBaseCategory.Economical,
                SpecialBonusType.AtmosphericAndHydrogenThrusterConsumption, 0.05,
                "cth-capture-base-space-orbital-elevator"),
            new SpecialBaseDefinition(SpecialBaseType.ZeroGLaboratory, "0g Laboratory",
                CaptureBaseType.Space, SpecialBaseCategory.Science, SpecialBonusType.IonThrusterConsumption, 0.05,
                "cth-capture-base-space-0g-laboratory")
        }.AsReadOnly();

        public static SpecialBaseDefinition Find(
            SpecialBaseType type
        ) {
            return All.FirstOrDefault(definition => definition.Type == type);
        }

        public static SpecialBaseDefinition FindByName(
            string name
        ) {
            var trimmed = name == null ? "" : name.Trim();
            return All.FirstOrDefault(definition =>
                string.Equals(definition.Name, trimmed, StringComparison.OrdinalIgnoreCase));
        }

        public static SpecialBaseCategory GetCategory(
            SpecialBaseType type
        ) {
            var definition = Find(type);
            return definition == null ? SpecialBaseCategory.None : definition.Category;
        }
    }
}