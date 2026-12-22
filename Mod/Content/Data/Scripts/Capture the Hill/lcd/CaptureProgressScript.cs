using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using VRageMath;
using IngameCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IngameTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>
    /// LCD script that shows the capture progress of the bases known to the grid owner's faction (requirement 0016).
    /// </summary>
    [MyTextSurfaceScript(ScriptId, "Capture the Hill: Capture Progress")]
    public class CaptureProgressScript : OwnerReportScript<CaptureProgressReport>
    {
        public const string ScriptId = "CthCaptureProgress";

        public CaptureProgressScript(
            IngameTextSurface surface,
            IngameCubeBlock block,
            Vector2 size
        ) : base(surface, block, size, CthCaptureProgressClient.Cache, MessageType.GetCaptureProgressReportRequest) {
        }
    }
}