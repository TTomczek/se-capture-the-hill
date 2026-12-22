using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph
{
    public static class GraphColors
    {
        public static readonly Color Own = new Color(0, 200, 60);
        public static readonly Color Neutral = new Color(255, 255, 255);
        public static readonly Color Other = new Color(230, 40, 40);

        private const float GreyedSaturationFactor = 0.5f;
        private const float GreyedWhiteValue = 0.6f;

        /// <summary>
        /// Own bases are green, neutral white and others' red. A node the faction cannot capture is drawn at 50%
        /// saturation. White has no saturation to reduce, so it is dimmed to stay distinguishable.
        /// </summary>
        public static Color GetNodeColor(
            GraphOwnership ownership,
            bool capturable
        ) {
            Color baseColor;
            switch (ownership)
            {
                case GraphOwnership.OwnFaction:
                    baseColor = Own;
                    break;
                case GraphOwnership.OtherFaction:
                    baseColor = Other;
                    break;
                default:
                    baseColor = Neutral;
                    break;
            }

            if (capturable)
            {
                return baseColor;
            }

            var hsv = ColorExtensions.ColorToHSV(baseColor);
            if (hsv.Y <= 0.001f)
            {
                hsv.Z *= GreyedWhiteValue;
            }
            else
            {
                hsv.Y *= GreyedSaturationFactor;
            }

            return ColorExtensions.HSVtoColor(hsv);
        }
    }

    /// <summary>
    /// Turns a graph snapshot and a view into the sprites drawn on the LCD panel.
    /// </summary>
    public static class GraphSpriteBuilder
    {
        public const string JoinFactionText = "Join a faction";
        public const string NoDiscoveredBasesText = "No discovered bases";
        public const string LoadingText = "Loading...";

        private const string Font = "White";
        private const string CircleSprite = "Circle";
        private const string RingSprite = "CircleHollow";
        private const string LineSprite = "SquareSimple";

        private static readonly Color DimColor = new Color(90, 90, 90);

        public static List<MySprite> Build(
            GraphSnapshot snapshot,
            GraphViewState view,
            Vector2 size,
            Color foreground
        ) {
            var sprites = new List<MySprite>();
            var unit = Math.Min(size.X, size.Y);
            var center = size / 2;

            if (snapshot == null)
            {
                sprites.Add(Text(LoadingText, center, unit * 0.006f, foreground));
                return sprites;
            }

            if (snapshot.Status == GraphStatus.NoFaction)
            {
                sprites.Add(Text(JoinFactionText, center, unit * 0.006f, foreground));
                return sprites;
            }

            var layer = view?.Layer ?? GraphLayer.SolarSystem;
            AddTitle(sprites, layer, view, size, unit, foreground);
            AddLayerDots(sprites, layer, size, unit, foreground);

            if (!snapshot.HasDiscoveredNodes)
            {
                // Centered in the area right of the layer dots
                sprites.Add(Text(NoDiscoveredBasesText, new Vector2(size.X * 0.56f, center.Y), unit * 0.004f,
                    foreground));
                return sprites;
            }

            var area = new Rectangle2(size.X * 0.16f, size.Y * 0.2f, size.X * 0.8f, size.Y * 0.68f);
            var nodes = GetNodes(snapshot, layer, view);
            var positions = nodes.ToDictionary(n => n.Name, n => area.Map(n.X, n.Y));

            foreach (var edge in layer == GraphLayer.SolarSystem ? snapshot.PlanetEdges : snapshot.BaseEdges)
            {
                Vector2 from;
                Vector2 to;
                if (positions.TryGetValue(edge.From, out from) && positions.TryGetValue(edge.To, out to))
                {
                    sprites.Add(Line(from, to, Math.Max(2f, unit * 0.006f), DimColor));
                }
            }

            var radius = unit * 0.035f;
            foreach (var node in nodes)
            {
                var position = positions[node.Name];
                sprites.Add(Sprite(CircleSprite, position, new Vector2(radius * 2, radius * 2),
                    GraphColors.GetNodeColor(node.Ownership, node.Capturable)));
                var highlighted = view != null && view.ShowSelection &&
                                  node.Name == (layer == GraphLayer.SolarSystem ? view.PlanetName : view.NodeName);
                if (highlighted)
                {
                    sprites.Add(Sprite(RingSprite, position, new Vector2(radius * 3, radius * 3), foreground));
                }

                var icon = GetCategoryIcon(node.SpecialCategory);
                if (icon != null)
                {
                    // Beside the node, so the node color keeps showing ownership and capturability.
                    sprites.Add(Sprite(icon, position + new Vector2(radius * 1.6f, -radius * 1.2f),
                        new Vector2(radius * 1.6f, radius * 1.6f), Color.White));
                }

                sprites.Add(Text(node.Label, position + new Vector2(0, radius * 1.3f), unit * 0.0025f, foreground));
            }

            return sprites;
        }

        public static string GetCategoryIcon(
            SpecialBaseCategory category
        ) {
            switch (category)
            {
                case SpecialBaseCategory.Production:
                    return "MyObjectBuilder_Component/Construction";
                case SpecialBaseCategory.Science:
                    return "MyObjectBuilder_Component/Computer";
                case SpecialBaseCategory.Economical:
                    return "MyObjectBuilder_PhysicalObject/SpaceCredit";
                case SpecialBaseCategory.Military:
                    return "MyObjectBuilder_AmmoMagazine/NATO_25x184mm";
                default:
                    return null;
            }
        }

        private static void AddTitle(
            List<MySprite> sprites,
            GraphLayer layer,
            GraphViewState view,
            Vector2 size,
            float unit,
            Color foreground
        ) {
            var title = layer != GraphLayer.SolarSystem && !string.IsNullOrEmpty(view?.PlanetName)
                ? view.PlanetName + " - " + layer.GetDisplayName()
                : layer.GetDisplayName();
            sprites.Add(Text(title, new Vector2(size.X / 2, size.Y * 0.02f), unit * 0.004f, foreground));
        }

        private static void AddLayerDots(
            List<MySprite> sprites,
            GraphLayer current,
            Vector2 size,
            float unit,
            Color foreground
        ) {
            var spacing = unit * 0.1f;
            var x = size.X * 0.06f;
            var top = size.Y / 2 - spacing * (GraphLayerExtensions.LayerCount - 1) / 2;
            for (var i = 0; i < GraphLayerExtensions.LayerCount; i++)
            {
                var isCurrent = i == (int)current;
                var diameter = unit * (isCurrent ? 0.05f : 0.03f);
                sprites.Add(Sprite(CircleSprite, new Vector2(x, top + spacing * i), new Vector2(diameter, diameter),
                    isCurrent ? foreground : DimColor));
            }
        }

        private sealed class Node
        {
            public string Name;
            public string Label;
            public float X;
            public float Y;
            public GraphOwnership Ownership;
            public bool Capturable;
            public SpecialBaseCategory SpecialCategory;
        }

        private static List<Node> GetNodes(
            GraphSnapshot snapshot,
            GraphLayer layer,
            GraphViewState view
        ) {
            if (layer == GraphLayer.SolarSystem)
            {
                return snapshot.Planets.Select(p => new Node
                {
                    Name = p.Name, Label = p.Name, X = p.X, Y = p.Y, Ownership = p.Ownership,
                    Capturable = p.Capturable
                }).ToList();
            }

            return snapshot.Bases.Where(b => b.GraphLayer == layer && b.PlanetName == view?.PlanetName)
                .Select(b => new Node
                {
                    Name = b.Name, Label = b.Label, X = b.X, Y = b.Y, Ownership = b.Ownership,
                    Capturable = b.Capturable, SpecialCategory = b.SpecialCategory
                }).ToList();
        }

        private static MySprite Text(
            string text,
            Vector2 position,
            float scale,
            Color color
        ) {
            var sprite = MySprite.CreateText(text, Font, color, scale, TextAlignment.CENTER);
            sprite.Position = position;
            return sprite;
        }

        private static MySprite Sprite(
            string name,
            Vector2 position,
            Vector2 size,
            Color color
        ) {
            var sprite = MySprite.CreateSprite(name, position, size);
            sprite.Color = color;
            return sprite;
        }

        private static MySprite Line(
            Vector2 from,
            Vector2 to,
            float thickness,
            Color color
        ) {
            var delta = to - from;
            var sprite = MySprite.CreateSprite(LineSprite, (from + to) / 2, new Vector2(delta.Length(), thickness));
            sprite.Color = color;
            sprite.RotationOrScale = (float)Math.Atan2(delta.Y, delta.X);
            return sprite;
        }

        private struct Rectangle2
        {
            private readonly float _x;
            private readonly float _y;
            private readonly float _width;
            private readonly float _height;

            public Rectangle2(
                float x,
                float y,
                float width,
                float height
            ) {
                _x = x;
                _y = y;
                _width = width;
                _height = height;
            }

            // Keeps the square aspect of the normalized layout and centers it inside the rectangle.
            public Vector2 Map(
                float nx,
                float ny
            ) {
                var side = Math.Min(_width, _height);
                return new Vector2(_x + (_width - side) / 2 + nx * side, _y + (_height - side) / 2 + ny * side);
            }
        }
    }
}