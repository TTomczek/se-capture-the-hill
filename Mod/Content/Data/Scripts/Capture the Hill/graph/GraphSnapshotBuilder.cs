using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.access;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph
{
    /// <summary>
    /// Builds the capture connection graph (requirement 0011) of one grid owner from the authoritative game state.
    /// </summary>
    public static class GraphSnapshotBuilder
    {
        /// <param name="ownerIdentityId">Identity of the owner of the grid the panel is on.</param>
        /// <param name="factionId">Faction of the owner, 0 if the owner is not in a faction.</param>
        /// <param name="viewerIds">Identities whose discoveries are shown: the owner and, if the faction broadcasts
        /// its discoveries, the faction members.</param>
        /// <param name="getDiscoverers">Identities that discovered the base with the given name.</param>
        public static GraphSnapshot Build(
            long ownerIdentityId,
            long factionId,
            ICollection<long> viewerIds,
            Func<string, IEnumerable<long>> getDiscoverers,
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet,
            Dictionary<string, List<string>> planetLinks,
            IList<GraphPlanetGeometry> geometry
        ) {
            var snapshot = new GraphSnapshot { OwnerIdentityId = ownerIdentityId };
            if (factionId == 0)
            {
                snapshot.Status = GraphStatus.NoFaction;
                return snapshot;
            }

            basesPerPlanet = basesPerPlanet ?? new Dictionary<string, List<CaptureBaseData>>();
            planetLinks = planetLinks ?? new Dictionary<string, List<string>>();
            geometry = geometry ?? new List<GraphPlanetGeometry>();
            snapshot.Geometry.AddRange(geometry);

            var viewers = new HashSet<long>(viewerIds ?? new long[0]);
            var discoveredPlanets = new List<DiscoveredPlanet>();
            foreach (var entry in basesPerPlanet.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                var allOnPlanet = (entry.Value ?? new List<CaptureBaseData>()).Where(b => b != null).ToList();
                var discovered = allOnPlanet
                    .Where(b => getDiscoverers(b.BaseName).Any(viewers.Contains))
                    .OrderBy(b => b.BaseName, StringComparer.Ordinal).ToList();
                if (discovered.Count > 0)
                {
                    discoveredPlanets.Add(new DiscoveredPlanet(entry.Key, allOnPlanet, discovered));
                }
            }

            var planetCenters = discoveredPlanets.Select(p => FindCenter(p, geometry)).ToList();
            var planetPositions = GraphLayout.ProjectDroppingFlattestAxis(planetCenters);

            for (var i = 0; i < discoveredPlanets.Count; i++)
            {
                var planet = discoveredPlanets[i];
                var baseNodes = BuildBaseNodes(planet, factionId, basesPerPlanet, planetLinks,
                    planetCenters[i], snapshot.BaseEdges);
                snapshot.Bases.AddRange(baseNodes);
                snapshot.Planets.Add(new GraphPlanetNode
                {
                    Name = planet.Name,
                    X = planetPositions[i].X,
                    Y = planetPositions[i].Y,
                    Ownership = GetPlanetOwnership(baseNodes),
                    Capturable = baseNodes.Any(b => b.Capturable)
                });
            }

            snapshot.PlanetEdges.AddRange(BuildPlanetEdges(planetLinks,
                new HashSet<string>(discoveredPlanets.Select(p => p.Name), StringComparer.OrdinalIgnoreCase)));
            return snapshot;
        }

        private static List<GraphBaseNode> BuildBaseNodes(
            DiscoveredPlanet planet,
            long factionId,
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet,
            Dictionary<string, List<string>> planetLinks,
            Vector3D planetCenter,
            List<GraphEdge> baseEdges
        ) {
            var nodes = new List<GraphBaseNode>();
            foreach (var typeGroup in planet.Discovered.GroupBy(b => b.CaptureBaseType))
            {
                var group = typeGroup.ToList();
                var positions = GraphLayout.ProjectOnTangentPlane(group.Select(b => b.Position).ToList(),
                    planetCenter);
                for (var i = 0; i < group.Count; i++)
                {
                    var data = group[i];
                    var ownership = GetOwnership(data.CurrentOwningFaction, factionId);
                    nodes.Add(new GraphBaseNode
                    {
                        Name = data.BaseName,
                        Label = GetLabel(data),
                        PlanetName = planet.Name,
                        Layer = (int)GraphLayerExtensions.FromBaseType(data.CaptureBaseType),
                        X = positions[i].X,
                        Y = positions[i].Y,
                        Ownership = ownership,
                        SpecialCategory = SpecialBaseCatalog.GetCategory(data.SpecialBase),
                        Capturable = ownership == GraphOwnership.OwnFaction ||
                                     CaptureAccessRules.Evaluate(factionId, data, basesPerPlanet, planetLinks) ==
                                     CaptureAccessDenial.None
                    });
                }

                for (var i = 0; i < group.Count; i++)
                {
                    for (var j = i + 1; j < group.Count; j++)
                    {
                        if (CaptureAccessRules.AreSameTypeNeighbors(group[i], group[j], planet.All))
                        {
                            baseEdges.Add(new GraphEdge(group[i].BaseName, group[j].BaseName));
                        }
                    }
                }
            }

            return nodes;
        }

        private static IEnumerable<GraphEdge> BuildPlanetEdges(
            Dictionary<string, List<string>> planetLinks,
            HashSet<string> shownPlanets
        ) {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var link in planetLinks.OrderBy(l => l.Key, StringComparer.Ordinal))
            {
                if (link.Value == null || !shownPlanets.Contains(link.Key))
                {
                    continue;
                }

                foreach (var destination in link.Value)
                {
                    if (!shownPlanets.Contains(destination) ||
                        string.Equals(destination, link.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var ordered = string.CompareOrdinal(link.Key, destination) < 0
                        ? new[] { link.Key, destination }
                        : new[] { destination, link.Key };
                    if (seen.Add(ordered[0] + "\n" + ordered[1]))
                    {
                        yield return new GraphEdge(ordered[0], ordered[1]);
                    }
                }
            }
        }

        // A planet is green if the faction owns a discovered base on it, else red if another faction does.
        private static GraphOwnership GetPlanetOwnership(
            List<GraphBaseNode> baseNodes
        ) {
            if (baseNodes.Any(b => b.Ownership == GraphOwnership.OwnFaction))
            {
                return GraphOwnership.OwnFaction;
            }

            return baseNodes.Any(b => b.Ownership == GraphOwnership.OtherFaction)
                ? GraphOwnership.OtherFaction
                : GraphOwnership.Neutral;
        }

        private static GraphOwnership GetOwnership(
            long owningFaction,
            long viewerFaction
        ) {
            if (owningFaction == 0)
            {
                return GraphOwnership.Neutral;
            }

            return owningFaction == viewerFaction ? GraphOwnership.OwnFaction : GraphOwnership.OtherFaction;
        }

        private static Vector3D FindCenter(
            DiscoveredPlanet planet,
            IList<GraphPlanetGeometry> geometry
        ) {
            var known = geometry.FirstOrDefault(g =>
                string.Equals(g.Name, planet.Name, StringComparison.OrdinalIgnoreCase));
            if (known != null)
            {
                return new Vector3D(known.CenterX, known.CenterY, known.CenterZ);
            }

            var sum = Vector3D.Zero;
            foreach (var data in planet.All)
            {
                sum += data.Position;
            }

            return sum / Math.Max(1, planet.All.Count);
        }

        // Base names end with "-<type>-<index>", e.g. "Earth-capture-base-Ground-2" -> "Ground 2".
        private static string GetLabel(
            CaptureBaseData data
        ) {
            var name = data.BaseName ?? string.Empty;
            var lastDash = name.LastIndexOf('-');
            int index;
            if (lastDash >= 0 && int.TryParse(name.Substring(lastDash + 1), out index))
            {
                return data.CaptureBaseType + " " + index;
            }

            return string.IsNullOrEmpty(name) ? data.CaptureBaseType.ToString() : name;
        }

        private sealed class DiscoveredPlanet
        {
            public readonly string Name;
            public readonly List<CaptureBaseData> All;
            public readonly List<CaptureBaseData> Discovered;

            public DiscoveredPlanet(
                string name,
                List<CaptureBaseData> all,
                List<CaptureBaseData> discovered
            ) {
                Name = name;
                All = all;
                Discovered = discovered;
            }
        }
    }
}