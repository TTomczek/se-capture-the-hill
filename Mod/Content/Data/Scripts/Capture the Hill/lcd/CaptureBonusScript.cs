using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using VRageMath;
using IngameCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IngameTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>
    /// LCD script that shows the special base bonuses of the grid owner's faction (requirement 0015).
    /// </summary>
    [MyTextSurfaceScript(ScriptId, "Capture the Hill: Base Bonuses")]
    public class CaptureBonusScript : OwnerReportScript<BonusReport>
    {
        public const string ScriptId = "CthCaptureBonuses";

        public CaptureBonusScript(
            IngameTextSurface surface,
            IngameCubeBlock block,
            Vector2 size
        ) : base(surface, block, size, CthBonusClient.Cache, MessageType.GetBonusReportRequest) {
        }
    }
}