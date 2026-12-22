using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI;
using VRageMath;
using MyAPIGateway = Sandbox.ModAPI.MyAPIGateway;
using IngameCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IngameTerminalBlock = Sandbox.ModAPI.Ingame.IMyTerminalBlock;
using IngameTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>
    /// Client side access to the game objects behind the capture graph panels.
    /// </summary>
    public static class GraphPanelAdapter
    {
        public static long GetGridOwner(
            IngameCubeBlock block
        ) {
            var modBlock = block as IMyCubeBlock;
            var bigOwners = modBlock?.CubeGrid?.BigOwners;
            if (bigOwners != null && bigOwners.Count > 0)
            {
                return bigOwners[0];
            }

            return block.OwnerId;
        }

        public static void RequestSnapshotIfStale(
            long ownerIdentityId
        ) {
            var frame = MyAPIGateway.Session.GameplayFrameCounter;
            if (!CthGraphClient.Cache.ShouldRequest(ownerIdentityId, frame))
            {
                return;
            }

            var message = new CthMessage(MessageType.GetGraphSnapshotRequest, ownerIdentityId.ToString());
            MyAPIGateway.Multiplayer.SendMessageToServer(NetworkChannels.ClientToServer,
                MyAPIGateway.Utilities.SerializeToBinary(message));
        }
    }

    /// <summary>
    /// LCD script that renders the capture connection graph (requirement 0011).
    /// </summary>
    [MyTextSurfaceScript(ScriptId, "Capture the Hill: Connection Graph")]
    public class CaptureGraphScript : MyTextSurfaceScriptBase
    {
        public const string ScriptId = "CthCaptureGraph";

        private readonly IngameTextSurface _surface;
        private readonly IngameCubeBlock _block;

        public override ScriptUpdate NeedsUpdate => ScriptUpdate.Update10;

        public CaptureGraphScript(
            IngameTextSurface surface,
            IngameCubeBlock block,
            Vector2 size
        ) : base(surface, block, size) {
            _surface = surface;
            _block = block;
        }

        public override void Run() {
            try
            {
                base.Run();
                Draw();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error drawing the capture graph: {ex.Message}");
            }
        }

        public override void Dispose() {
            base.Dispose();
            CthGraphClient.PanelStates.Remove(_block.EntityId);
        }

        private void Draw() {
            var ownerId = GraphPanelAdapter.GetGridOwner(_block);
            GraphPanelAdapter.RequestSnapshotIfStale(ownerId);

            var customData = (_block as IngameTerminalBlock)?.CustomData;
            var mode = GraphSettings.ParseMode(customData);
            var snapshot = CthGraphClient.Cache.Get(ownerId);
            var view = GraphViewResolver.Resolve(snapshot, mode, _block.GetPosition(), CthGraphClient.PanelStates,
                _block.EntityId);

            var viewportSize = _surface.SurfaceSize;
            var offset = (_surface.TextureSize - viewportSize) / 2f;
            var sprites = GraphSpriteBuilder.Build(snapshot, view, viewportSize, ForegroundColor);

            using (var frame = _surface.DrawFrame())
            {
                var background = MySprite.CreateSprite("SquareSimple", offset + viewportSize / 2, viewportSize);
                background.Color = BackgroundColor;
                frame.Add(background);

                foreach (var sprite in sprites)
                {
                    var positioned = sprite;
                    if (positioned.Position.HasValue)
                    {
                        positioned.Position = positioned.Position.Value + offset;
                    }

                    frame.Add(positioned);
                }
            }
        }
    }
}