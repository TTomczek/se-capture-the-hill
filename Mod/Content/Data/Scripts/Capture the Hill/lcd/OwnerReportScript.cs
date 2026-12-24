using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using VRage.Game.GUI.TextPanel;
using VRageMath;
using MyAPIGateway = Sandbox.ModAPI.MyAPIGateway;
using IngameCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IngameTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>Base of the LCD scripts which show a report about the grid owner's faction as scrolling rows.</summary>
    public abstract class OwnerReportScript<TReport> : MyTextSurfaceScriptBase where TReport : class, IOwnerReport
    {
        private const float TextScale = 0.7f;
        private const float LineHeight = 30f * TextScale;
        private const float CharWidth = 18f * TextScale;
        private const float Padding = 10f;

        private readonly IngameTextSurface _surface;
        private readonly IngameCubeBlock _block;
        private readonly OwnerReportCache<TReport> _cache;
        private readonly MessageType _requestType;
        private readonly RowScroller _scroller = new RowScroller();

        private List<string> _rows;
        private TReport _rowsReport;
        private Vector2 _rowsSize;

        public override ScriptUpdate NeedsUpdate => ScriptUpdate.Update10;

        protected OwnerReportScript(
            IngameTextSurface surface,
            IngameCubeBlock block,
            Vector2 size,
            OwnerReportCache<TReport> cache,
            MessageType requestType
        ) : base(surface, block, size) {
            _surface = surface;
            _block = block;
            _cache = cache;
            _requestType = requestType;
        }

        public override void Run() {
            try
            {
                base.Run();
                Draw();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error drawing the {_requestType} panel: {ex}");
            }
        }

        private void Draw() {
            var ownerId = GraphPanelAdapter.GetGridOwner(_block);
            var now = MyAPIGateway.Session.GameplayFrameCounter;
            if (_cache.ShouldRequest(ownerId, now))
            {
                var message = new CthMessage(_requestType, ownerId.ToString());
                MyAPIGateway.Multiplayer.SendMessageToServer(NetworkChannels.ClientToServer,
                    MyAPIGateway.Utilities.SerializeToBinary(message));
            }

            var report = _cache.Get(ownerId, now);
            var viewportSize = _surface.SurfaceSize;
            var offset = (_surface.TextureSize - viewportSize) / 2f;

            using (var frame = _surface.DrawFrame())
            {
                var background = MySprite.CreateSprite("SquareSimple", offset + viewportSize / 2, viewportSize);
                background.Color = BackgroundColor;
                frame.Add(background);

                AddContent(frame, report, offset, viewportSize, now);
            }
        }

        /// <summary>Draws the report on top of the background; by default as scrolling text rows.</summary>
        /// <param name="report">Null while the first report is loading.</param>
        protected virtual void AddContent(
            MySpriteDrawFrame frame,
            TReport report,
            Vector2 offset,
            Vector2 viewportSize,
            int now
        ) {
            var visibleRows = Math.Max(1, (int)((viewportSize.Y - 2 * Padding) / LineHeight));
            if (_rows == null || report != _rowsReport || viewportSize != _rowsSize)
            {
                _rows = LayoutRows(report == null ? new[] { "Loading..." } : report.GetDisplayRows(),
                    (int)((viewportSize.X - 2 * Padding) / CharWidth), visibleRows);
                _rowsReport = report;
                _rowsSize = viewportSize;
            }

            var rows = _rows;
            var first = _scroller.GetOffset(rows.Count, visibleRows, now);

            for (var i = first; i < rows.Count && i < first + visibleRows; i++)
            {
                AddTextRow(frame, rows[i], offset, i - first);
            }
        }

        /// <summary>Turns the report rows into text lines; lines beyond the visible ones are scrolled.</summary>
        protected virtual List<string> LayoutRows(
            IList<string> rows,
            int maxChars,
            int visibleRows
        ) {
            return TextRowLayout.Wrap(rows, maxChars);
        }

        private void AddTextRow(
            MySpriteDrawFrame frame,
            string row,
            Vector2 offset,
            int line
        ) {
            var text = MySprite.CreateText(row, "White", ForegroundColor, TextScale, TextAlignment.LEFT);
            text.Position = offset + new Vector2(Padding, Padding + line * LineHeight);
            frame.Add(text);
        }
    }
}