using System;
using System.Collections.Generic;
using System.Globalization;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>Lays out the leaderboard panel (requirement 0014), relative to the visible surface area.</summary>
    public static class LeaderboardSpriteBuilder
    {
        public const string HeadingText = "Leaderboard";
        public static readonly Color Gold = new Color(255, 215, 0);
        public static readonly Color Silver = new Color(192, 192, 192);
        public static readonly Color Bronze = new Color(205, 127, 50);

        private const float HeadingScale = 1f;
        private const float TextScale = 0.7f;
        private const float HeadingHeight = 30f * HeadingScale;
        private const float LineHeight = 30f * TextScale;
        private const float Padding = 10f;
        private const float DividerHeight = 2f;

        private const float NameGap = 10f;

        // Height needed for the header and one faction row.
        private const float MinHeight = 3 * Padding + HeadingHeight + 3 * LineHeight;

        /// <param name="measureWidth">Width in pixels of a text drawn at the given scale.</param>
        public static List<MySprite> Build(
            LeaderboardReport report,
            Vector2 size,
            Color foreground,
            RowScroller scroller,
            int frame,
            Func<string, float, float> measureWidth
        ) {
            // Short panels get the whole layout shrunk, so that at least one faction row stays visible.
            var zoom = Math.Min(1f, size.Y / MinHeight);
            var sprites = Layout(report, size / zoom, foreground, scroller, frame, measureWidth);
            for (var i = 0; i < sprites.Count; i++)
            {
                var sprite = sprites[i];
                sprite.Position = sprite.Position * zoom;
                if (sprite.Type == SpriteType.TEXT)
                {
                    sprite.RotationOrScale *= zoom;
                }
                else
                {
                    sprite.Size = sprite.Size * zoom;
                }

                sprites[i] = sprite;
            }

            return sprites;
        }

        private static List<MySprite> Layout(
            LeaderboardReport report,
            Vector2 size,
            Color foreground,
            RowScroller scroller,
            int frame,
            Func<string, float, float> measureWidth
        ) {
            var sprites = new List<MySprite>();
            var center = size.X / 2;
            if (report == null || report.Status != LeaderboardStatus.Ok)
            {
                var message = report == null ? "Loading..." : report.GetDisplayRows()[0];
                sprites.Add(Text(message, new Vector2(center, Padding), foreground, TextScale,
                    TextAlignment.CENTER));
                return sprites;
            }

            var y = Padding;
            sprites.Add(Text(HeadingText, new Vector2(center, y), foreground, HeadingScale, TextAlignment.CENTER));
            y += HeadingHeight;
            sprites.Add(Text($"Round: {report.RoundNumber}", new Vector2(center, y), foreground, TextScale,
                TextAlignment.CENTER));
            y += LineHeight;
            sprites.Add(Text($"Points to win: {report.PointsToWin}", new Vector2(center, y), foreground, TextScale,
                TextAlignment.CENTER));
            y += LineHeight + Padding / 2;

            var divider = MySprite.CreateSprite("SquareSimple", new Vector2(center, y),
                new Vector2(size.X - 2 * Padding, DividerHeight));
            divider.Color = foreground;
            sprites.Add(divider);
            y += Padding / 2;

            var entries = report.Entries;
            if (entries == null || entries.Count == 0)
            {
                sprites.Add(Text(LeaderboardReport.NoScoresText, new Vector2(center, y), foreground, TextScale,
                    TextAlignment.CENTER));
                return sprites;
            }

            var visibleRows = Math.Max(1, (int)((size.Y - y - Padding) / LineHeight));
            var first = scroller.GetOffset(entries.Count, visibleRows, frame);
            for (var i = first; i < entries.Count && i < first + visibleRows; i++)
            {
                AddRow(sprites, entries[i], i, y + (i - first) * LineHeight, size.X, foreground, measureWidth);
            }

            return sprites;
        }

        private static void AddRow(
            List<MySprite> sprites,
            LeaderboardEntry entry,
            int rank,
            float y,
            float width,
            Color foreground,
            Func<string, float, float> measureWidth
        ) {
            var points = entry.Points.ToString(CultureInfo.InvariantCulture);
            var nameWidth = width - 2 * Padding - NameGap - measureWidth(points, TextScale);
            var name = entry.FactionName;
            for (var length = name.Length - 1; length > 0 && measureWidth(name, TextScale) > nameWidth; length--)
            {
                name = entry.FactionName.Substring(0, length) + "...";
            }

            var color = rank == 0 ? Gold : rank == 1 ? Silver : rank == 2 ? Bronze : foreground;

            sprites.Add(Text(name, new Vector2(Padding, y), color, TextScale, TextAlignment.LEFT));
            if (entry.IsGridFaction)
            {
                // The game has no bold LCD font, so the name is drawn twice with a slight offset.
                sprites.Add(Text(name, new Vector2(Padding + 1, y), color, TextScale, TextAlignment.LEFT));
            }

            sprites.Add(Text(points, new Vector2(width - Padding, y), foreground, TextScale, TextAlignment.RIGHT));
        }

        private static MySprite Text(
            string text,
            Vector2 position,
            Color color,
            float scale,
            TextAlignment alignment
        ) {
            var sprite = MySprite.CreateText(text, "White", color, scale, alignment);
            sprite.Position = position;
            return sprite;
        }
    }
}