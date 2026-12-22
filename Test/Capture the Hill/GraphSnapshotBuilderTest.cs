using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class GraphSnapshotBuilderTest
    {
        private const long Owner = 100;
        private const long Teammate = 101;
        private const long Faction = 1;
        private const long Enemy = 2;

        private static CaptureBaseData MakeBase(
            string planet,
            string name,
            CaptureBaseType type,
            double x,
            long owner = 0
        ) {
            var data = new CaptureBaseData(planet, name, name, name, type, currentOwningFaction: owner);
            data.SetPosition(new Vector3D(x, 1000, 0));
            return data;
        }

        private static Dictionary<string, List<CaptureBaseData>> Planets(
            params CaptureBaseData[] bases
        ) {
            return bases.GroupBy(b => b.PlanetName).ToDictionary(g => g.Key, g => g.ToList());
        }

        private static List<GraphPlanetGeometry> Geometry(
            params string[] planetNames
        ) {
            return planetNames.Select((name, i) => new GraphPlanetGeometry
                { Name = name, CenterX = i * 100000, Radius = 1000 }).ToList();
        }

        private static GraphSnapshot Build(
            Dictionary<string, List<CaptureBaseData>> bases,
            Dictionary<string, List<long>> discovered,
            long factionId = Faction,
            long[] viewers = null,
            Dictionary<string, List<string>> links = null
        ) {
            return GraphSnapshotBuilder.Build(Owner, factionId, viewers ?? new[] { Owner },
                name => discovered.ContainsKey(name) ? discovered[name] : new List<long>(), bases,
                links ?? new Dictionary<string, List<string>>(), Geometry(bases.Keys.ToArray()));
        }

        /// <summary>
        /// An owner without a faction gets no graph, only the join-a-faction status.
        /// </summary>
        [TestMethod]
        public void Build_WhenOwnerHasNoFaction_ReturnsNoFactionStatusWithoutNodes() {
            var a = MakeBase("A", "a-1", CaptureBaseType.Ground, 0);

            var snapshot = Build(Planets(a), new Dictionary<string, List<long>> { { "a-1", new List<long> { Owner } } },
                0);

            Assert.AreEqual(GraphStatus.NoFaction, snapshot.Status);
            Assert.AreEqual(0, snapshot.Planets.Count);
            Assert.AreEqual(0, snapshot.Bases.Count);
        }

        /// <summary>
        /// Undiscovered bases, their edges and planets without a discovered base are hidden.
        /// </summary>
        [TestMethod]
        public void Build_HidesUndiscoveredBasesEdgesAndPlanets() {
            var known = MakeBase("A", "a-Ground-1", CaptureBaseType.Ground, 0);
            var hidden = MakeBase("A", "a-Ground-2", CaptureBaseType.Ground, 100);
            var unknownPlanetBase = MakeBase("B", "b-Ground-1", CaptureBaseType.Ground, 0);
            var links = new Dictionary<string, List<string>> { { "A", new List<string> { "B" } } };

            var snapshot = Build(Planets(known, hidden, unknownPlanetBase),
                new Dictionary<string, List<long>> { { "a-Ground-1", new List<long> { Owner } } }, links: links);

            CollectionAssert.AreEqual(new[] { "A" }, snapshot.Planets.Select(p => p.Name).ToList());
            CollectionAssert.AreEqual(new[] { "a-Ground-1" }, snapshot.Bases.Select(b => b.Name).ToList());
            Assert.AreEqual(0, snapshot.BaseEdges.Count);
            Assert.AreEqual(0, snapshot.PlanetEdges.Count);
        }

        /// <summary>
        /// Faction members' discoveries count only when they are part of the viewers (broadcast enabled).
        /// </summary>
        [TestMethod]
        public void Build_ShowsTeammateDiscoveriesOnlyWhenTeammateIsViewer() {
            var a = MakeBase("A", "a-Ground-1", CaptureBaseType.Ground, 0);
            var discovered = new Dictionary<string, List<long>> { { "a-Ground-1", new List<long> { Teammate } } };

            var withoutBroadcast = Build(Planets(a), discovered);
            var withBroadcast = Build(Planets(a), discovered, viewers: new[] { Owner, Teammate });

            Assert.IsFalse(withoutBroadcast.HasDiscoveredNodes);
            Assert.IsTrue(withBroadcast.HasDiscoveredNodes);
        }

        /// <summary>
        /// Own bases are own-faction, neutral bases neutral and bases of other factions other-faction.
        /// </summary>
        [TestMethod]
        public void Build_AssignsOwnershipRelativeToTheGridFaction() {
            var own = MakeBase("A", "a-Ground-1", CaptureBaseType.Ground, 0, Faction);
            var neutral = MakeBase("A", "a-Ground-2", CaptureBaseType.Ground, 100);
            var enemy = MakeBase("A", "a-Ground-3", CaptureBaseType.Ground, 200, Enemy);
            var all = new List<long> { Owner };
            var discovered = new Dictionary<string, List<long>>
                { { "a-Ground-1", all }, { "a-Ground-2", all }, { "a-Ground-3", all } };

            var snapshot = Build(Planets(own, neutral, enemy), discovered);

            Assert.AreEqual(GraphOwnership.OwnFaction, snapshot.Bases.Single(b => b.Name == "a-Ground-1").Ownership);
            Assert.AreEqual(GraphOwnership.Neutral, snapshot.Bases.Single(b => b.Name == "a-Ground-2").Ownership);
            Assert.AreEqual(GraphOwnership.OtherFaction, snapshot.Bases.Single(b => b.Name == "a-Ground-3").Ownership);
            Assert.AreEqual(GraphOwnership.OwnFaction, snapshot.Planets.Single().Ownership);
        }

        /// <summary>
        /// A base that fails the access rules of requirement 0010 is not capturable; owned bases are.
        /// </summary>
        [TestMethod]
        public void Build_MarksBasesBlockedByAccessRulesAsNotCapturable() {
            var own = MakeBase("A", "a-Ground-1", CaptureBaseType.Ground, 0, Faction);
            var farGround = MakeBase("A", "a-Ground-5", CaptureBaseType.Ground, 9000);
            var near = new[]
            {
                MakeBase("A", "a-Ground-2", CaptureBaseType.Ground, 100),
                MakeBase("A", "a-Ground-3", CaptureBaseType.Ground, 200),
                MakeBase("A", "a-Ground-4", CaptureBaseType.Ground, 300)
            };
            var otherPlanet = MakeBase("B", "b-Ground-1", CaptureBaseType.Ground, 0);
            var all = new List<long> { Owner };
            var bases = Planets(new[] { own, farGround, otherPlanet }.Concat(near).ToArray());
            var discovered = bases.Values.SelectMany(l => l).ToDictionary(b => b.BaseName, b => all);

            var snapshot = Build(bases, discovered);

            Assert.IsTrue(snapshot.Bases.Single(b => b.Name == "a-Ground-1").Capturable);
            Assert.IsTrue(snapshot.Bases.Single(b => b.Name == "a-Ground-2").Capturable);
            Assert.IsFalse(snapshot.Bases.Single(b => b.Name == "a-Ground-5").Capturable);
            Assert.IsFalse(snapshot.Bases.Single(b => b.Name == "b-Ground-1").Capturable);
            Assert.IsFalse(snapshot.Planets.Single(p => p.Name == "B").Capturable);
            Assert.IsTrue(snapshot.Planets.Single(p => p.Name == "A").Capturable);
        }

        /// <summary>
        /// Edges connect discovered same-type neighbours of a planet and planets linked on the solar system layer,
        /// each pair only once.
        /// </summary>
        [TestMethod]
        public void Build_CreatesSameTypeAndPlanetEdgesWithoutCrossTypeOrDuplicateEdges() {
            var ground1 = MakeBase("A", "a-Ground-1", CaptureBaseType.Ground, 0);
            var ground2 = MakeBase("A", "a-Ground-2", CaptureBaseType.Ground, 100);
            var space1 = MakeBase("A", "a-Space-1", CaptureBaseType.Space, 0);
            var other = MakeBase("B", "b-Ground-1", CaptureBaseType.Ground, 0);
            var all = new List<long> { Owner };
            var bases = Planets(ground1, ground2, space1, other);
            var discovered = bases.Values.SelectMany(l => l).ToDictionary(b => b.BaseName, b => all);
            var links = new Dictionary<string, List<string>>
                { { "A", new List<string> { "B" } }, { "B", new List<string> { "A" } } };

            var snapshot = Build(bases, discovered, links: links);

            Assert.AreEqual(1, snapshot.BaseEdges.Count);
            Assert.AreEqual("a-Ground-1", snapshot.BaseEdges[0].From);
            Assert.AreEqual("a-Ground-2", snapshot.BaseEdges[0].To);
            Assert.AreEqual(1, snapshot.PlanetEdges.Count);
        }

        /// <summary>
        /// Layouts are normalized to the unit square.
        /// </summary>
        [TestMethod]
        public void Build_PlacesNodesInsideTheUnitSquare() {
            var bases = new[]
            {
                MakeBase("A", "a-Ground-1", CaptureBaseType.Ground, 0),
                MakeBase("A", "a-Ground-2", CaptureBaseType.Ground, 500),
                MakeBase("A", "a-Ground-3", CaptureBaseType.Ground, 900)
            };
            var all = new List<long> { Owner };

            var snapshot = Build(Planets(bases), bases.ToDictionary(b => b.BaseName, b => all));

            Assert.IsTrue(snapshot.Bases.All(b => b.X >= 0 && b.X <= 1 && b.Y >= 0 && b.Y <= 1));
            Assert.IsTrue(snapshot.Bases.Max(b => b.X) - snapshot.Bases.Min(b => b.X) > 0.9f ||
                          snapshot.Bases.Max(b => b.Y) - snapshot.Bases.Min(b => b.Y) > 0.9f);
        }
    }
}