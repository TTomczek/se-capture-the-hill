using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.access
{
    /// <summary>
    /// Maintains the persisted directed planet links used for interplanetary expansion. Each planet links to its
    /// two closest planets; extra links make every planet reachable from every other planet.
    /// </summary>
    public static class PlanetLinkGraph
    {
        public const int NearestPlanetCount = 2;

        /// <summary>
        /// Adds links for planets that have none yet and the fallback links needed for full reachability.
        /// Existing links are never changed, so random tie decisions stay stable. Returns true if links were added.
        /// </summary>
        public static bool EnsureLinks(
            IEnumerable<CthPlanetInfo> planets,
            Dictionary<string, List<string>> links,
            Random random
        ) {
            if (planets == null || links == null)
            {
                return false;
            }

            random = random ?? new Random();
            var planetList = planets.Where(p => p != null && p.Name != null)
                .GroupBy(p => p.Name).Select(g => g.First()).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
            var changed = false;

            foreach (var planet in planetList)
            {
                if (links.ContainsKey(planet.Name))
                {
                    continue;
                }

                var candidates = planetList.Where(other => other != planet)
                    .Select(other => new Candidate(other.Name, Distance(planet, other))).ToList();
                links[planet.Name] = SelectNearest(candidates, NearestPlanetCount, random);
                changed = true;
            }

            foreach (var source in planetList)
            {
                changed |= AddFallbackLinks(source, planetList, links, random);
            }

            return changed;
        }

        public static HashSet<string> GetDestinations(
            Dictionary<string, List<string>> links,
            string sourcePlanetName
        ) {
            var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (links == null)
            {
                return destinations;
            }

            foreach (var entry in links)
            {
                if (string.Equals(entry.Key, sourcePlanetName, StringComparison.OrdinalIgnoreCase) &&
                    entry.Value != null)
                {
                    destinations.UnionWith(entry.Value);
                }
            }

            return destinations;
        }

        private static bool AddFallbackLinks(
            CthPlanetInfo source,
            List<CthPlanetInfo> planets,
            Dictionary<string, List<string>> links,
            Random random
        ) {
            var changed = false;
            var reachable = GetReachable(source.Name, planets, links);
            while (reachable.Count < planets.Count)
            {
                var best = new List<KeyValuePair<CthPlanetInfo, CthPlanetInfo>>();
                var bestDistance = double.MaxValue;
                foreach (var from in planets.Where(p => reachable.Contains(p.Name)))
                {
                    foreach (var to in planets.Where(p => !reachable.Contains(p.Name)))
                    {
                        var distance = Distance(from, to);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best.Clear();
                        }

                        if (distance == bestDistance)
                        {
                            best.Add(new KeyValuePair<CthPlanetInfo, CthPlanetInfo>(from, to));
                        }
                    }
                }

                var chosen = best[random.Next(best.Count)];
                List<string> destinations;
                if (!links.TryGetValue(chosen.Key.Name, out destinations) || destinations == null)
                {
                    destinations = new List<string>();
                    links[chosen.Key.Name] = destinations;
                }

                destinations.Add(chosen.Value.Name);
                changed = true;
                reachable = GetReachable(source.Name, planets, links);
            }

            return changed;
        }

        private static HashSet<string> GetReachable(
            string sourceName,
            List<CthPlanetInfo> planets,
            Dictionary<string, List<string>> links
        ) {
            var known = new HashSet<string>(planets.Select(p => p.Name));
            var reachable = new HashSet<string> { sourceName };
            var pending = new Queue<string>();
            pending.Enqueue(sourceName);
            while (pending.Count > 0)
            {
                var current = pending.Dequeue();
                List<string> destinations;
                if (!links.TryGetValue(current, out destinations) || destinations == null)
                {
                    continue;
                }

                foreach (var destination in destinations)
                {
                    if (known.Contains(destination) && reachable.Add(destination))
                    {
                        pending.Enqueue(destination);
                    }
                }
            }

            return reachable;
        }

        private static List<string> SelectNearest(
            List<Candidate> candidates,
            int count,
            Random random
        ) {
            if (candidates.Count <= count)
            {
                return candidates.Select(c => c.Name).ToList();
            }

            var sorted = candidates.OrderBy(c => c.Distance).ToList();
            var cutoff = sorted[count - 1].Distance;
            var selected = sorted.Where(c => c.Distance < cutoff).Select(c => c.Name).ToList();
            var tied = sorted.Where(c => c.Distance == cutoff).Select(c => c.Name).ToList();
            while (selected.Count < count)
            {
                var index = random.Next(tied.Count);
                selected.Add(tied[index]);
                tied.RemoveAt(index);
            }

            return selected;
        }

        private static double Distance(
            CthPlanetInfo a,
            CthPlanetInfo b
        ) {
            return (a.PlanetPosition - b.PlanetPosition).Length();
        }

        private struct Candidate
        {
            public readonly string Name;
            public readonly double Distance;

            public Candidate(
                string name,
                double distance
            ) {
                Name = name;
                Distance = distance;
            }
        }
    }
}