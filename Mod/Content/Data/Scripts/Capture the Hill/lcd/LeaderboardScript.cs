using System.Text;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using VRage.Game.GUI.TextPanel;
using VRageMath;
using IngameCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IngameTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>
    /// LCD script that shows the leaderboard of the current round (requirement 0014).
    /// </summary>
    [MyTextSurfaceScript(ScriptId, "Capture the Hill: Leaderboard")]
    public class LeaderboardScript : OwnerReportScript<LeaderboardReport>
    {
        public const string ScriptId = "CthLeaderboard";

        private readonly RowScroller _scroller = new RowScroller();
        private readonly IngameTextSurface _surface;
        private readonly StringBuilder _measureBuffer = new StringBuilder();

        public LeaderboardScript(
            IngameTextSurface surface,
            IngameCubeBlock block,
            Vector2 size
        ) : base(surface, block, size, CthLeaderboardClient.Cache, MessageType.GetLeaderboardReportRequest) {
            _surface = surface;
        }

        private float MeasureWidth(
            string text,
            float scale
        ) {
            _measureBuffer.Clear().Append(text);
            return _surface.MeasureStringInPixels(_measureBuffer, "White", scale).X;
        }

        protected override void AddContent(
            MySpriteDrawFrame frame,
            LeaderboardReport report,
            Vector2 offset,
            Vector2 viewportSize,
            int now
        ) {
            foreach (var sprite in LeaderboardSpriteBuilder.Build(report, viewportSize, ForegroundColor, _scroller,
                         now, MeasureWidth))
            {
                var positioned = sprite;
                positioned.Position = offset + sprite.Position;
                frame.Add(positioned);
            }
        }
    }
}