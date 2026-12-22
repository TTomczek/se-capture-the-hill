using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.access;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class CaptureAccessRulesTest
    {
        private const long Faction = 1;
        private const long Other = 2;

        private static CaptureBaseData MakeBase(
            string planet,
            string name,
            CaptureBaseType type,
            double x,
            long owner = 0
        ) {
            var data = new CaptureBaseData(planet, name, name, name, type, currentOwningFaction: owner);
            data.SetPosition(new Vector3D(x, 0, 0));
            return data;
        }

        private static Dictionary<string, List<CaptureBaseData>> Planets(
            params CaptureBaseData[] bases
        ) {
            return bases.GroupBy(b => b.PlanetName).ToDictionary(g => g.Key, g => g.ToList());
        }

        private static CaptureAccessDenial Evaluate(
            CaptureBaseData target,
            Dictionary<string, List<CaptureBaseData>> bases,
            Dictionary<string, List<string>> links = null
        ) {
            return CaptureAccessRules.Evaluate(Faction, target, bases,
                links ?? new Dictionary<string, List<string>>());
        }

        /// <summary>
        /// A faction without bases may capture ground and space bases, even those owned by another faction.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenFactionOwnsNoBases_AllowsGroundAndSpaceBasesOnAnyPlanet() {
            var ground = MakeBase("A", "g", CaptureBaseType.Ground, 0, Other);
            var space = MakeBase("B", "s", CaptureBaseType.Space, 0);
            var bases = Planets(ground, space);

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(ground, bases));
            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(space, bases));
        }

        /// <summary>
        /// Atmosphere bases are not eligible for the no-base exception.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenFactionOwnsNoBases_DeniesAtmosphereBase() {
            var atmo = MakeBase("A", "a", CaptureBaseType.Atmosphere, 0);

            Assert.AreEqual(CaptureAccessDenial.AtmosphereNotEligible, Evaluate(atmo, Planets(atmo)));
        }

        /// <summary>
        /// Neighboring available base types are adjacent regardless of distance.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenTargetTypeIsNeighboringAvailableLayer_AllowsAtAnyDistance() {
            var owned = MakeBase("A", "g1", CaptureBaseType.Ground, 0, Faction);
            var atmo = MakeBase("A", "a1", CaptureBaseType.Atmosphere, 1000000);

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(atmo, Planets(owned, atmo)));
        }

        /// <summary>
        /// A present Atmosphere layer blocks direct capture access between Ground and Space bases.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenIntermediateBaseTypeExists_DeniesNonNeighboringLayer() {
            var ownedGround = MakeBase("A", "g1", CaptureBaseType.Ground, 0, Faction);
            var atmosphere = MakeBase("A", "a1", CaptureBaseType.Atmosphere, 1000000);
            var space = MakeBase("A", "s1", CaptureBaseType.Space, 2000000);
            var bases = Planets(ownedGround, atmosphere, space);

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(atmosphere, bases));
            Assert.AreEqual(CaptureAccessDenial.NoAdjacentBase, Evaluate(space, bases));

            var ownedAtmosphere = MakeBase("A", "a1", CaptureBaseType.Atmosphere, 1000000, Faction);
            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(space, Planets(ownedGround, ownedAtmosphere, space)));
        }

        /// <summary>
        /// When an intermediate base type is absent, the remaining types become neighbors.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenIntermediateBaseTypeIsAbsent_AllowsAdjacentAvailableLayer() {
            var ownedGround = MakeBase("A", "g1", CaptureBaseType.Ground, 0, Faction);
            var space = MakeBase("A", "s1", CaptureBaseType.Space, 2000000);

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(space, Planets(ownedGround, space)));
        }

        /// <summary>
        /// A same-type base is adjacent only if it is among the three closest bases of that type.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenSameTypeBaseIsFourthClosest_DeniesAsNotAdjacent() {
            var owned = MakeBase("A", "g0", CaptureBaseType.Ground, 0, Faction);
            var third = MakeBase("A", "g3", CaptureBaseType.Ground, 30);
            var fourth = MakeBase("A", "g4", CaptureBaseType.Ground, 40);
            var bases = Planets(owned, MakeBase("A", "g1", CaptureBaseType.Ground, 10),
                MakeBase("A", "g2", CaptureBaseType.Ground, 20), third, fourth);

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(third, bases));
            Assert.AreEqual(CaptureAccessDenial.NoAdjacentBase, Evaluate(fourth, bases));
        }

        /// <summary>
        /// All bases tied at the third-closest distance are adjacent; ranking includes bases of other owners.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenBasesTieAtThirdClosest_AllAreAdjacent() {
            var owned = MakeBase("A", "g0", CaptureBaseType.Ground, 0, Faction);
            var tiedA = MakeBase("A", "g3", CaptureBaseType.Ground, 30);
            var tiedB = MakeBase("A", "g4", CaptureBaseType.Ground, -30);
            var far = MakeBase("A", "g5", CaptureBaseType.Ground, 50);
            var bases = Planets(owned, MakeBase("A", "g1", CaptureBaseType.Ground, 10, Other),
                MakeBase("A", "g2", CaptureBaseType.Ground, -20), tiedA, tiedB, far);

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(tiedA, bases));
            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(tiedB, bases));
            Assert.AreEqual(CaptureAccessDenial.NoAdjacentBase, Evaluate(far, bases));
        }

        /// <summary>
        /// Adjacency from any owned base is enough.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenAnyOwnedBaseIsAdjacent_Allows() {
            var ownedFar = MakeBase("A", "g0", CaptureBaseType.Ground, 0, Faction);
            var ownedNear = MakeBase("A", "g9", CaptureBaseType.Ground, 100, Faction);
            var target = MakeBase("A", "g8", CaptureBaseType.Ground, 105);
            var bases = Planets(ownedFar, ownedNear, target, MakeBase("A", "g1", CaptureBaseType.Ground, 10),
                MakeBase("A", "g2", CaptureBaseType.Ground, 20), MakeBase("A", "g3", CaptureBaseType.Ground, 30));

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(target, bases));
        }

        /// <summary>
        /// Without any owned space base the faction cannot expand to another planet.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenOnlyOtherPlanetOwnedWithoutSpaceBase_DeniesNoSpaceBase() {
            var owned = MakeBase("A", "g0", CaptureBaseType.Ground, 0, Faction);
            var target = MakeBase("B", "s1", CaptureBaseType.Space, 0);

            Assert.AreEqual(CaptureAccessDenial.NoSpaceBase, Evaluate(target, Planets(owned, target)));
        }

        /// <summary>
        /// A space base only reaches planets it links to.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenTargetPlanetIsNotLinked_DeniesPlanetNotReachable() {
            var owned = MakeBase("A", "s0", CaptureBaseType.Space, 0, Faction);
            var target = MakeBase("B", "s1", CaptureBaseType.Space, 0);
            var links = new Dictionary<string, List<string>> { { "A", new List<string> { "C" } } };

            Assert.AreEqual(CaptureAccessDenial.PlanetNotReachable,
                Evaluate(target, Planets(owned, target), links));
        }

        /// <summary>
        /// A linked planet can only be entered through its highest available base type, bypassing adjacency.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenEnteringLinkedPlanet_OnlyHighestBaseTypeIsAllowed() {
            var owned = MakeBase("A", "s0", CaptureBaseType.Space, 0, Faction);
            var entrySpace = MakeBase("B", "s1", CaptureBaseType.Space, 0, Other);
            var ground = MakeBase("B", "g1", CaptureBaseType.Ground, 0);
            var bases = Planets(owned, entrySpace, ground);
            var links = new Dictionary<string, List<string>> { { "A", new List<string> { "B" } } };

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(entrySpace, bases, links));
            Assert.AreEqual(CaptureAccessDenial.NotEntryBase, Evaluate(ground, bases, links));
        }

        /// <summary>
        /// Without space bases on the target planet the highest available type (atmosphere) is the entry base.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenTargetPlanetHasNoSpaceBases_AtmosphereIsEntryBase() {
            var owned = MakeBase("A", "s0", CaptureBaseType.Space, 0, Faction);
            var atmo = MakeBase("B", "a1", CaptureBaseType.Atmosphere, 0);
            var ground = MakeBase("B", "g1", CaptureBaseType.Ground, 0);
            var bases = Planets(owned, atmo, ground);
            var links = new Dictionary<string, List<string>> { { "A", new List<string> { "B" } } };

            Assert.AreEqual(CaptureAccessDenial.None, Evaluate(atmo, bases, links));
            Assert.AreEqual(CaptureAccessDenial.NotEntryBase, Evaluate(ground, bases, links));
        }

        /// <summary>
        /// Once the faction owns a base on the planet, normal local adjacency applies again.
        /// </summary>
        [TestMethod]
        public void Evaluate_WhenFactionAlreadyHoldsEntryBase_RequiresLocalAdjacency() {
            var ownedSpaceA = MakeBase("A", "s0", CaptureBaseType.Space, 0, Faction);
            var entry = MakeBase("B", "s1", CaptureBaseType.Space, 0, Faction);
            var sameType = Enumerable.Range(2, 4)
                .Select(i => MakeBase("B", "s" + i, CaptureBaseType.Space, i * 10)).ToList();
            var bases = Planets(new[] { ownedSpaceA, entry }.Concat(sameType).ToArray());
            var links = new Dictionary<string, List<string>> { { "A", new List<string> { "B" } } };

            Assert.AreEqual(CaptureAccessDenial.NoAdjacentBase, Evaluate(sameType.Last(), bases, links));
        }
    }

    [TestClass]
    public class PlanetLinkGraphTest
    {
        private static CthPlanetInfo Planet(
            string name,
            double x
        ) {
            return new CthPlanetInfo(name, 1000, new Vector3D(x, 0, 0));
        }

        private static bool Reaches(
            Dictionary<string, List<string>> links,
            string from,
            string to
        ) {
            var seen = new HashSet<string> { from };
            var queue = new Queue<string>(seen);
            while (queue.Count > 0)
            {
                List<string> next;
                if (!links.TryGetValue(queue.Dequeue(), out next))
                {
                    continue;
                }

                foreach (var name in next.Where(seen.Add))
                {
                    queue.Enqueue(name);
                }
            }

            return seen.Contains(to);
        }

        /// <summary>
        /// Each planet links to its two closest planets and every planet stays reachable from every planet.
        /// </summary>
        [TestMethod]
        public void EnsureLinks_LinksTwoNearestPlanetsAndKeepsEveryPlanetReachable() {
            var planets = new[]
            {
                Planet("A", 0), Planet("B", 10), Planet("C", 20), Planet("D", 1000),
                Planet("E", 1010)
            };
            var links = new Dictionary<string, List<string>>();

            var changed = PlanetLinkGraph.EnsureLinks(planets, links, new Random(1));

            Assert.IsTrue(changed);
            CollectionAssert.AreEquivalent(new[] { "B", "C" }, links["A"]);
            foreach (var from in planets)
            {
                foreach (var to in planets)
                {
                    Assert.IsTrue(Reaches(links, from.Name, to.Name), from.Name + " -> " + to.Name);
                }
            }
        }

        /// <summary>
        /// Ties at the two-planet cutoff are decided once and stay stable on later calls.
        /// </summary>
        [TestMethod]
        public void EnsureLinks_WhenTiedAtCutoff_PicksOneRandomlyAndKeepsChoiceStable() {
            var planets = new[] { Planet("A", 0), Planet("B", 10), Planet("C", 20), Planet("D", -20) };
            var links = new Dictionary<string, List<string>>();

            PlanetLinkGraph.EnsureLinks(planets, links, new Random(3));
            var first = links["A"].Take(2).ToList();
            var changed = PlanetLinkGraph.EnsureLinks(planets, links, new Random(99));

            Assert.AreEqual(2, first.Count);
            CollectionAssert.Contains(first, "B");
            CollectionAssert.AreEqual(first, links["A"].Take(2).ToList());
            Assert.IsFalse(changed);
        }

        /// <summary>
        /// Planets with fewer than two neighbours link to all of them.
        /// </summary>
        [TestMethod]
        public void EnsureLinks_WhenFewPlanets_LinksAllOthers() {
            var links = new Dictionary<string, List<string>>();

            PlanetLinkGraph.EnsureLinks(new[] { Planet("A", 0), Planet("B", 10) }, links, new Random(1));

            CollectionAssert.AreEqual(new[] { "B" }, links["A"]);
            CollectionAssert.AreEqual(new[] { "A" }, links["B"]);
        }
    }
}