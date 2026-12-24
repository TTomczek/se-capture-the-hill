using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using VRageMath;
using IngameCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IngameTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>LCD script that shows the latest gameplay events (requirement 0017).</summary>
    [MyTextSurfaceScript(ScriptId, "Capture the Hill: Events")]
    public class EventHistoryScript : OwnerReportScript<EventReport>
    {
        public const string ScriptId = "CthEvents";

        public EventHistoryScript(
            IngameTextSurface surface,
            IngameCubeBlock block,
            Vector2 size
        ) : base(surface, block, size, CthEventClient.Cache, MessageType.GetEventReportRequest) {
        }

        protected override List<string> LayoutRows(
            IList<string> rows,
            int maxChars,
            int visibleRows
        ) {
            return EventRowLayout.Fit(rows, maxChars, visibleRows);
        }
    }
}