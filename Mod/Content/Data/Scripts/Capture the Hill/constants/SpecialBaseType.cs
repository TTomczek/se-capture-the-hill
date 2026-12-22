namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants
{
    // Persisted in the save game, so existing values must not be renumbered.
    public enum SpecialBaseType
    {
        None = 0,
        GeothermalPowerPlant = 1,
        MineralMine = 2,
        ResourceProcessingPlanet = 3,
        AtmosphericLaboratory = 4,
        PlanetaryTradeHub = 5,
        PlanetaryDefenseStation = 6,
        SolarFarm = 7,
        OrbitalElevator = 8,
        ZeroGLaboratory = 9
    }

    public enum SpecialBaseCategory
    {
        None = 0,
        Production = 1,
        Science = 2,
        Economical = 3,
        Military = 4
    }

    public enum SpecialBonusType
    {
        HydrogenEnginePower,
        MinedResources,
        RefineryYield,
        WindTurbinePower,
        TradePrices,
        CaptureProgressLoss,
        SolarPanelPower,
        AtmosphericAndHydrogenThrusterConsumption,
        IonThrusterConsumption
    }
}