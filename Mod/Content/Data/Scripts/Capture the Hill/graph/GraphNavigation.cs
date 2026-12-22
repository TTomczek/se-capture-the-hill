using System;
using System.Collections.Generic;
using System.Linq;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph
{
    public enum GraphMode
    {
        Automatic,
        Manual
    }

    public enum GraphDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>
    /// What a panel currently visualizes. <see cref="NodeName"/> is the highlighted node, which is only set in
    /// manual mode: the selected base on a base layer. On the solar system layer the highlighted node is the planet.
    /// </summary>
    public sealed class GraphViewState
    {
        public GraphLayer Layer;
        public string PlanetName;
        public string NodeName;

        /// <summary>True in manual mode, where the selected node is highlighted.</summary>
        public bool ShowSelection;

        public GraphViewState Clone() {
            return new GraphViewState
            {
                Layer = Layer, PlanetName = PlanetName, NodeName = NodeName, ShowSelection = ShowSelection
            };
        }
    }

    public static class GraphSettings
    {
        public const string ModeKey = "Mode";

        /// <summary>
        /// Reads the Mode key (<c>Mode=Manual</c> or <c>Mode: Manual</c>) of the panel's custom data. A missing or
        /// invalid value means automatic mode.
        /// </summary>
        public static GraphMode ParseMode(
            string customData
        ) {
            if (string.IsNullOrEmpty(customData))
            {
                return GraphMode.Automatic;
            }

            foreach (var rawLine in customData.Split('\n'))
            {
                var line = rawLine.Trim();
                var separator = line.IndexOfAny(new[] { '=', ':' });
                if (separator <= 0 ||
                    !string.Equals(line.Substring(0, separator).Trim(), ModeKey, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var value = line.Substring(separator + 1).Trim();
                if (string.Equals(value, "Manual", StringComparison.OrdinalIgnoreCase))
                {
                    return GraphMode.Manual;
                }

                return GraphMode.Automatic;
            }

            return GraphMode.Automatic;
        }
    }

    /// <summary>
    /// Automatic mode: picks the layer from the altitude of the grid above the closest planet.
    /// </summary>
    public static class GraphAutoLayerSelector
    {
        /// <summary>
        /// Ground bases lie on the surface, so the ground layer starts below this altitude.
        /// </summary>
        public const double GroundLayerAltitude = 2000;

        public const double HysteresisFraction = 0.05;

        public sealed class Result
        {
            public GraphLayer Layer;
            public string PlanetName;
        }

        /// <param name="previousLayer">Layer shown before, used for the hysteresis; null on the first selection.</param>
        public static Result Select(
            GraphLayer? previousLayer,
            Vector3D gridPosition,
            IList<GraphPlanetGeometry> planets
        ) {
            GraphPlanetGeometry closest = null;
            var closestAltitude = double.MaxValue;
            foreach (var planet in planets ?? new List<GraphPlanetGeometry>())
            {
                var center = new Vector3D(planet.CenterX, planet.CenterY, planet.CenterZ);
                var altitude = (gridPosition - center).Length() - planet.Radius;
                if (altitude < closestAltitude)
                {
                    closestAltitude = altitude;
                    closest = planet;
                }
            }

            if (closest == null)
            {
                return new Result { Layer = previousLayer ?? GraphLayer.SolarSystem };
            }

            var ground = GroundLayerAltitude;
            var atmosphere = closest.AtmosphereBaseHeight > 0 ? closest.AtmosphereBaseHeight : ground;
            var space = Math.Max(Math.Max(closest.SpaceBaseHeight, atmosphere), ground);
            atmosphere = Math.Min(atmosphere, space);
            ground = Math.Min(ground, atmosphere);
            var boundaries = new[] { space, atmosphere, ground };

            // Boundary k separates layer k from layer k + 1. The hysteresis widens the layer that is currently shown.
            var layerIndex = 0;
            for (var k = 0; k < boundaries.Length; k++)
            {
                var factor = 1.0;
                if (previousLayer.HasValue)
                {
                    factor = (int)previousLayer.Value > k ? 1 + HysteresisFraction : 1 - HysteresisFraction;
                }

                if (closestAltitude < boundaries[k] * factor)
                {
                    layerIndex = k + 1;
                }
                else
                {
                    break;
                }
            }

            return new Result { Layer = (GraphLayer)layerIndex, PlanetName = closest.Name };
        }
    }

    /// <summary>
    /// Manual mode: the Up, Down, Left and Right actions of the panel.
    /// </summary>
    public static class GraphNavigator
    {
        private static readonly GraphLayer[] BaseLayersTopDown =
            { GraphLayer.Space, GraphLayer.Atmosphere, GraphLayer.Ground };

        public static List<GraphLayer> GetAvailableBaseLayers(
            GraphSnapshot snapshot,
            string planetName
        ) {
            return BaseLayersTopDown.Where(layer => GetBasesOf(snapshot, planetName, layer).Count > 0).ToList();
        }

        /// <summary>
        /// Repairs a view state after the snapshot changed: unknown planets and nodes fall back to the first
        /// available one and layers without bases fall back to the highest layer that has some.
        /// </summary>
        public static GraphViewState Normalize(
            GraphViewState state,
            GraphSnapshot snapshot
        ) {
            var result = state == null ? new GraphViewState() : state.Clone();
            var planets = OrderPlanets(snapshot);
            if (planets.Count == 0)
            {
                return new GraphViewState { Layer = GraphLayer.SolarSystem };
            }

            if (planets.All(p => p.Name != result.PlanetName))
            {
                result.PlanetName = planets[0].Name;
            }

            if (result.Layer == GraphLayer.SolarSystem)
            {
                result.NodeName = null;
                return result;
            }

            var available = GetAvailableBaseLayers(snapshot, result.PlanetName);
            if (available.Count == 0)
            {
                result.Layer = GraphLayer.SolarSystem;
                result.NodeName = null;
                return result;
            }

            if (!available.Contains(result.Layer))
            {
                result.Layer = available[0];
                result.NodeName = null;
            }

            var bases = GetBasesOf(snapshot, result.PlanetName, result.Layer);
            if (bases.All(b => b.Name != result.NodeName))
            {
                result.NodeName = bases[0].Name;
            }

            return result;
        }

        public static GraphViewState Move(
            GraphViewState state,
            GraphSnapshot snapshot,
            GraphDirection direction
        ) {
            var current = Normalize(state, snapshot);
            if (!snapshot.HasDiscoveredNodes)
            {
                return current;
            }

            switch (direction)
            {
                case GraphDirection.Left:
                    return Cycle(current, snapshot, -1);
                case GraphDirection.Right:
                    return Cycle(current, snapshot, 1);
                case GraphDirection.Down:
                    return MoveDown(current, snapshot);
                default:
                    return MoveUp(current, snapshot);
            }
        }

        private static GraphViewState Cycle(
            GraphViewState current,
            GraphSnapshot snapshot,
            int step
        ) {
            var result = current.Clone();
            if (current.Layer == GraphLayer.SolarSystem)
            {
                var planets = OrderPlanets(snapshot);
                var index = planets.FindIndex(p => p.Name == current.PlanetName);
                result.PlanetName = planets[Wrap(index + step, planets.Count)].Name;
                return result;
            }

            var bases = GetBasesOf(snapshot, current.PlanetName, current.Layer);
            var baseIndex = bases.FindIndex(b => b.Name == current.NodeName);
            result.NodeName = bases[Wrap(baseIndex + step, bases.Count)].Name;
            return result;
        }

        private static GraphViewState MoveDown(
            GraphViewState current,
            GraphSnapshot snapshot
        ) {
            var available = GetAvailableBaseLayers(snapshot, current.PlanetName);
            var next = current.Layer == GraphLayer.SolarSystem
                ? available.Cast<GraphLayer?>().FirstOrDefault()
                : available.Cast<GraphLayer?>().FirstOrDefault(layer => layer > current.Layer);
            if (!next.HasValue)
            {
                return current;
            }

            return Normalize(new GraphViewState { Layer = next.Value, PlanetName = current.PlanetName }, snapshot);
        }

        private static GraphViewState MoveUp(
            GraphViewState current,
            GraphSnapshot snapshot
        ) {
            if (current.Layer == GraphLayer.SolarSystem)
            {
                return current;
            }

            var next = GetAvailableBaseLayers(snapshot, current.PlanetName).Cast<GraphLayer?>()
                .LastOrDefault(layer => layer < current.Layer);
            var layerToShow = next ?? GraphLayer.SolarSystem;
            return Normalize(new GraphViewState { Layer = layerToShow, PlanetName = current.PlanetName }, snapshot);
        }

        private static List<GraphPlanetNode> OrderPlanets(
            GraphSnapshot snapshot
        ) {
            return snapshot.Planets.OrderBy(p => p.X).ThenBy(p => p.Y).ThenBy(p => p.Name, StringComparer.Ordinal)
                .ToList();
        }

        private static List<GraphBaseNode> GetBasesOf(
            GraphSnapshot snapshot,
            string planetName,
            GraphLayer layer
        ) {
            return snapshot.Bases.Where(b => b.PlanetName == planetName && b.GraphLayer == layer)
                .OrderBy(b => b.X).ThenBy(b => b.Y).ThenBy(b => b.Name, StringComparer.Ordinal).ToList();
        }

        private static int Wrap(
            int index,
            int count
        ) {
            return ((index % count) + count) % count;
        }
    }
}