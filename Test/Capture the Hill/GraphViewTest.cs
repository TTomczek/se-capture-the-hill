using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class GraphViewTest
    {
        private static GraphPlanetGeometry Planet(
            string name = "A"
        ) {
            // Radius 1000, space bases at 100 km altitude, atmosphere bases at 10 km altitude.
            return new GraphPlanetGeometry
            {
                Name = name, Radius = 1000, SpaceBaseHeight = 100000, AtmosphereBaseHeight = 10000
            };
        }

        private static GraphAutoLayerSelector.Result Select(
            double altitude,
            GraphLayer? previous = null
        ) {
            return GraphAutoLayerSelector.Select(previous, new Vector3D(1000 + altitude, 0, 0),
                new List<GraphPlanetGeometry> { Planet() });
        }

        private static GraphSnapshot Snapshot() {
            var snapshot = new GraphSnapshot();
            snapshot.Planets.Add(new GraphPlanetNode { Name = "A", X = 0 });
            snapshot.Planets.Add(new GraphPlanetNode { Name = "B", X = 1 });
            snapshot.Bases.Add(new GraphBaseNode { Name = "a-space", PlanetName = "A", Layer = (int)GraphLayer.Space });
            snapshot.Bases.Add(new GraphBaseNode
                { Name = "a-ground-1", PlanetName = "A", Layer = (int)GraphLayer.Ground, X = 0 });
            snapshot.Bases.Add(new GraphBaseNode
                { Name = "a-ground-2", PlanetName = "A", Layer = (int)GraphLayer.Ground, X = 1 });
            snapshot.Bases.Add(new GraphBaseNode
                { Name = "b-atmo", PlanetName = "B", Layer = (int)GraphLayer.Atmosphere });
            return snapshot;
        }

        /// <summary>
        /// A missing or invalid Mode value means automatic mode; Manual is read case-insensitively.
        /// </summary>
        [TestMethod]
        public void ParseMode_DefaultsToAutomaticUnlessManualIsSet() {
            Assert.AreEqual(GraphMode.Automatic, GraphSettings.ParseMode(null));
            Assert.AreEqual(GraphMode.Automatic, GraphSettings.ParseMode("Other=1"));
            Assert.AreEqual(GraphMode.Automatic, GraphSettings.ParseMode("Mode=Sideways"));
            Assert.AreEqual(GraphMode.Manual, GraphSettings.ParseMode("foo=bar\nmode = manual\n"));
            Assert.AreEqual(GraphMode.Manual, GraphSettings.ParseMode("Mode: Manual"));
        }

        /// <summary>
        /// The layer follows the altitude above the planet through the base heights.
        /// </summary>
        [TestMethod]
        public void Select_PicksLayerFromAltitudeAboveClosestPlanet() {
            Assert.AreEqual(GraphLayer.SolarSystem, Select(150000).Layer);
            Assert.AreEqual(GraphLayer.Space, Select(50000).Layer);
            Assert.AreEqual(GraphLayer.Atmosphere, Select(5000).Layer);
            Assert.AreEqual(GraphLayer.Ground, Select(500).Layer);
            Assert.AreEqual("A", Select(500).PlanetName);
        }

        /// <summary>
        /// The planet shown is the closest one, measured to its surface.
        /// </summary>
        [TestMethod]
        public void Select_UsesThePlanetClosestToTheGrid() {
            var near = Planet("Near");
            near.CenterX = 50000;
            var far = Planet("Far");
            far.CenterX = -500000;

            var result = GraphAutoLayerSelector.Select(null, new Vector3D(52000, 0, 0),
                new List<GraphPlanetGeometry> { far, near });

            Assert.AreEqual("Near", result.PlanetName);
        }

        /// <summary>
        /// Layer changes need to cross the boundary by 5% of its height to avoid flickering.
        /// </summary>
        [TestMethod]
        public void Select_AppliesHysteresisAroundLayerBoundaries() {
            // Atmosphere boundary at 10 km: Atmosphere -> Space needs more than 10.5 km, Space -> Atmosphere less than 9.5 km.
            Assert.AreEqual(GraphLayer.Atmosphere, Select(10400, GraphLayer.Atmosphere).Layer);
            Assert.AreEqual(GraphLayer.Space, Select(10600, GraphLayer.Atmosphere).Layer);
            Assert.AreEqual(GraphLayer.Space, Select(9600, GraphLayer.Space).Layer);
            Assert.AreEqual(GraphLayer.Atmosphere, Select(9400, GraphLayer.Space).Layer);
        }

        /// <summary>
        /// Down from the solar system goes to the highest base layer with discovered bases of the selected planet,
        /// skipping layers without bases.
        /// </summary>
        [TestMethod]
        public void Move_DownFromSolarSystem_EntersHighestAvailableLayerOfSelectedPlanet() {
            var snapshot = Snapshot();

            var onA = GraphNavigator.Move(new GraphViewState { PlanetName = "A" }, snapshot, GraphDirection.Down);
            var onB = GraphNavigator.Move(new GraphViewState { PlanetName = "B" }, snapshot, GraphDirection.Down);

            Assert.AreEqual(GraphLayer.Space, onA.Layer);
            Assert.AreEqual("A", onA.PlanetName);
            Assert.AreEqual(GraphLayer.Atmosphere, onB.Layer);
        }

        /// <summary>
        /// Down skips layers without bases; Up returns to the solar system from the highest available layer.
        /// </summary>
        [TestMethod]
        public void Move_UpAndDown_SkipLayersWithoutBasesAndReturnToSolarSystem() {
            var snapshot = Snapshot();
            var state = new GraphViewState { Layer = GraphLayer.Space, PlanetName = "A" };

            var down = GraphNavigator.Move(state, snapshot, GraphDirection.Down);
            var downAtBottom = GraphNavigator.Move(down, snapshot, GraphDirection.Down);
            var up = GraphNavigator.Move(down, snapshot, GraphDirection.Up);
            var upAtTop = GraphNavigator.Move(up, snapshot, GraphDirection.Up);

            Assert.AreEqual(GraphLayer.Ground, down.Layer);
            Assert.AreEqual(GraphLayer.Ground, downAtBottom.Layer);
            Assert.AreEqual(GraphLayer.Space, up.Layer);
            Assert.AreEqual(GraphLayer.SolarSystem, upAtTop.Layer);
            Assert.AreEqual("A", upAtTop.PlanetName);
        }

        /// <summary>
        /// Left and Right cycle through the planets on the solar system layer and wrap around.
        /// </summary>
        [TestMethod]
        public void Move_LeftRight_CyclesPlanetsOnSolarSystemLayer() {
            var snapshot = Snapshot();
            var onA = new GraphViewState { PlanetName = "A" };

            var right = GraphNavigator.Move(onA, snapshot, GraphDirection.Right);
            var wrapped = GraphNavigator.Move(right, snapshot, GraphDirection.Right);
            var left = GraphNavigator.Move(onA, snapshot, GraphDirection.Left);

            Assert.AreEqual("B", right.PlanetName);
            Assert.AreEqual("A", wrapped.PlanetName);
            Assert.AreEqual("B", left.PlanetName);
        }

        /// <summary>
        /// On a base layer Left and Right cycle only the discovered bases of the current planet and layer.
        /// </summary>
        [TestMethod]
        public void Move_LeftRight_CyclesBasesOfCurrentPlanetOnBaseLayer() {
            var snapshot = Snapshot();
            var state = new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "A", NodeName = "a-ground-1" };

            var right = GraphNavigator.Move(state, snapshot, GraphDirection.Right);
            var wrapped = GraphNavigator.Move(right, snapshot, GraphDirection.Right);

            Assert.AreEqual("a-ground-2", right.NodeName);
            Assert.AreEqual("a-ground-1", wrapped.NodeName);
            Assert.AreEqual("A", wrapped.PlanetName);
        }

        /// <summary>
        /// A selection that is no longer valid falls back to something that exists, and an empty snapshot resets
        /// the view.
        /// </summary>
        [TestMethod]
        public void Normalize_RepairsInvalidSelections() {
            var snapshot = Snapshot();

            var repaired = GraphNavigator.Normalize(
                new GraphViewState { Layer = GraphLayer.Atmosphere, PlanetName = "A", NodeName = "gone" }, snapshot);
            var empty = GraphNavigator.Normalize(new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "A" },
                new GraphSnapshot());

            Assert.AreEqual(GraphLayer.Space, repaired.Layer);
            Assert.AreEqual("a-space", repaired.NodeName);
            Assert.AreEqual(GraphLayer.SolarSystem, empty.Layer);
        }

        /// <summary>
        /// Manual mode keeps the panel's own selection, automatic mode follows the altitude.
        /// </summary>
        [TestMethod]
        public void Resolve_UsesPanelSelectionInManualModeAndAltitudeInAutomaticMode() {
            var snapshot = Snapshot();
            snapshot.Geometry.Add(Planet());
            var states = new GraphPanelStates();
            states.SetManual(7, new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "A" });

            var manual = GraphViewResolver.Resolve(snapshot, GraphMode.Manual, new Vector3D(1000 + 50000, 0, 0),
                states, 7);
            var automatic = GraphViewResolver.Resolve(snapshot, GraphMode.Automatic, new Vector3D(1000 + 50000, 0, 0),
                states, 7);

            Assert.AreEqual(GraphLayer.Ground, manual.Layer);
            Assert.IsTrue(manual.ShowSelection);
            Assert.AreEqual(GraphLayer.Space, automatic.Layer);
            Assert.IsFalse(automatic.ShowSelection);
        }

        /// <summary>
        /// Requests to the server are throttled per owner.
        /// </summary>
        [TestMethod]
        public void ShouldRequest_ThrottlesRequestsPerOwner() {
            var cache = new GraphSnapshotCache();

            Assert.IsTrue(cache.ShouldRequest(1, 1000));
            Assert.IsFalse(cache.ShouldRequest(1, 1000 + GraphSnapshotCache.RequestIntervalFrames - 1));
            Assert.IsTrue(cache.ShouldRequest(2, 1001));
            Assert.IsTrue(cache.ShouldRequest(1, 1000 + GraphSnapshotCache.RequestIntervalFrames));
        }

        /// <summary>
        /// Positions are projected into the unit square keeping the aspect ratio; a single point is centered.
        /// </summary>
        [TestMethod]
        public void Project_NormalizesPointsAndCentersSinglePoint() {
            var points = new List<Vector3D> { new Vector3D(0, 0, 0), new Vector3D(400, 0, 0), new Vector3D(0, 0, 100) };

            var projected = GraphLayout.Project(points, Vector3D.Up);
            var single = GraphLayout.Project(new List<Vector3D> { new Vector3D(5, 5, 5) }, Vector3D.Up);

            Assert.IsTrue(projected.All(p => p.X >= -0.001f && p.X <= 1.001f && p.Y >= -0.001f && p.Y <= 1.001f));
            Assert.AreEqual(1f, Math.Max(projected.Max(p => p.X) - projected.Min(p => p.X),
                projected.Max(p => p.Y) - projected.Min(p => p.Y)), 0.001f);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), single[0]);
        }
    }
}