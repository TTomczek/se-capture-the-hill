using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class GraphSpriteBuilderTest
    {
        private static readonly Vector2 Size = new Vector2(512, 512);

        private static List<MySprite> Build(
            GraphSnapshot snapshot,
            GraphViewState view
        ) {
            return GraphSpriteBuilder.Build(snapshot, view, Size, Color.White);
        }

        private static GraphSnapshot SnapshotWithPlanets() {
            var snapshot = new GraphSnapshot();
            snapshot.Planets.Add(new GraphPlanetNode
                { Name = "A", X = 0, Y = 0, Ownership = GraphOwnership.OwnFaction, Capturable = true });
            snapshot.Planets.Add(new GraphPlanetNode
                { Name = "B", X = 1, Y = 1, Ownership = GraphOwnership.OtherFaction, Capturable = false });
            snapshot.PlanetEdges.Add(new GraphEdge("A", "B"));
            snapshot.Bases.Add(new GraphBaseNode
            {
                Name = "a-g", Label = "Ground 1", PlanetName = "A", Layer = (int)GraphLayer.Ground,
                Ownership = GraphOwnership.Neutral, Capturable = true
            });
            return snapshot;
        }

        private static List<string> Texts(
            List<MySprite> sprites
        ) {
            return sprites.Where(s => s.Type == SpriteType.TEXT).Select(s => s.Data).ToList();
        }

        /// <summary>
        /// An owner without a faction sees only the join-a-faction text instead of the graph.
        /// </summary>
        [TestMethod]
        public void Build_WhenOwnerHasNoFaction_ShowsOnlyJoinAFactionText() {
            var sprites = Build(new GraphSnapshot { Status = GraphStatus.NoFaction },
                new GraphViewState());

            CollectionAssert.AreEqual(new[] { GraphSpriteBuilder.JoinFactionText }, Texts(sprites));
            Assert.AreEqual(1, sprites.Count);
        }

        /// <summary>
        /// Without discovered nodes the graph is empty and the no-discovered-bases text is shown.
        /// </summary>
        [TestMethod]
        public void Build_WhenNothingIsDiscovered_ShowsNoDiscoveredBasesText() {
            var sprites = Build(new GraphSnapshot(), new GraphViewState());

            CollectionAssert.Contains(Texts(sprites), GraphSpriteBuilder.NoDiscoveredBasesText);
            Assert.IsFalse(sprites.Any(s => s.Type == SpriteType.TEXTURE && s.Data == "SquareSimple"));
        }

        /// <summary>
        /// Before the first server response a loading text is shown.
        /// </summary>
        [TestMethod]
        public void Build_WhenSnapshotIsMissing_ShowsLoadingText() {
            CollectionAssert.AreEqual(new[] { GraphSpriteBuilder.LoadingText },
                Texts(Build(null, new GraphViewState())));
        }

        /// <summary>
        /// The layer name is shown centered at the top and exactly one dot per layer is drawn on the left, with
        /// only the current layer's dot highlighted.
        /// </summary>
        [TestMethod]
        public void Build_DrawsLayerTitleAndOneDotPerLayerWithCurrentHighlighted() {
            var sprites = Build(SnapshotWithPlanets(), new GraphViewState { Layer = GraphLayer.SolarSystem });

            var title = sprites.First(s => s.Type == SpriteType.TEXT);
            Assert.AreEqual("Solar System", title.Data);
            Assert.AreEqual(Size.X / 2, title.Position.Value.X, 0.01f);
            Assert.AreEqual(TextAlignment.CENTER, title.Alignment);

            var dots = sprites.Where(s => s.Type == SpriteType.TEXTURE && s.Data == "Circle" &&
                                          s.Position.Value.X < Size.X * 0.1f).ToList();
            Assert.AreEqual(4, dots.Count);
            Assert.AreEqual(Size.Y / 2, dots.Average(d => d.Position.Value.Y), 0.01f);
            Assert.AreEqual(1, dots.Count(d => d.Color.Value == Color.White));
            var highlighted = dots.Single(d => d.Color.Value == Color.White);
            Assert.AreEqual(dots.Min(d => d.Position.Value.Y), highlighted.Position.Value.Y, 0.01f);
        }

        /// <summary>
        /// Capturable nodes use the full ownership color, others are drawn desaturated.
        /// </summary>
        [TestMethod]
        public void GetNodeColor_GreysOutNodesThatCannotBeCaptured() {
            var full = GraphColors.GetNodeColor(GraphOwnership.OtherFaction, true);
            var greyed = GraphColors.GetNodeColor(GraphOwnership.OtherFaction, false);
            var greyedWhite = GraphColors.GetNodeColor(GraphOwnership.Neutral, false);

            Assert.AreEqual(GraphColors.Other, full);
            Assert.AreEqual(GraphColors.Neutral, GraphColors.GetNodeColor(GraphOwnership.Neutral, true));
            Assert.AreNotEqual(full, greyed);
            Assert.IsTrue(greyed.R > greyed.G && greyed.R > greyed.B);
            Assert.AreNotEqual(GraphColors.Neutral, greyedWhite);
            Assert.AreEqual(greyedWhite.R, greyedWhite.G);
            Assert.AreEqual(GraphColors.Own, GraphColors.GetNodeColor(GraphOwnership.OwnFaction, true));
        }

        /// <summary>
        /// The solar system layer draws planets and their links, a base layer draws only the bases of the viewed
        /// planet.
        /// </summary>
        [TestMethod]
        public void Build_DrawsNodesOfTheCurrentLayerOnly() {
            var snapshot = SnapshotWithPlanets();

            var solar = Build(snapshot, new GraphViewState { Layer = GraphLayer.SolarSystem });
            var ground = Build(snapshot, new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "A" });
            var groundOfB = Build(snapshot, new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "B" });

            CollectionAssert.IsSubsetOf(new[] { "A", "B" }, Texts(solar));
            Assert.IsTrue(solar.Any(s => s.Data == "SquareSimple"));
            CollectionAssert.Contains(Texts(ground), "Ground 1");
            CollectionAssert.DoesNotContain(Texts(ground), "B");
            CollectionAssert.DoesNotContain(Texts(groundOfB), "Ground 1");
        }

        /// <summary>
        /// Base layers show "Planet - Layer" as a single centered heading.
        /// </summary>
        [TestMethod]
        public void Build_OnBaseLayer_ShowsPlanetAndLayerInOneHeading() {
            var sprites = Build(SnapshotWithPlanets(),
                new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "A" });

            Assert.AreEqual("A - Ground", Texts(sprites).First());
            Assert.AreEqual(1, sprites.Count(s => s.Type == SpriteType.TEXT && s.Position.Value.Y < Size.Y * 0.1f));
        }

        /// <summary>
        /// Only manual mode highlights the selected node with a ring.
        /// </summary>
        [TestMethod]
        public void Build_HighlightsSelectedNodeOnlyInManualMode() {
            var snapshot = SnapshotWithPlanets();

            var manual = Build(snapshot,
                new GraphViewState { Layer = GraphLayer.SolarSystem, PlanetName = "B", ShowSelection = true });
            var automatic = Build(snapshot, new GraphViewState { Layer = GraphLayer.SolarSystem, PlanetName = "B" });

            Assert.AreEqual(1, manual.Count(s => s.Data == "CircleHollow"));
            Assert.AreEqual(0, automatic.Count(s => s.Data == "CircleHollow"));
        }
    }
}