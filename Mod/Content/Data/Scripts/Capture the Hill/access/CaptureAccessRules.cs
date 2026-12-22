using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.access
{
    public enum CaptureAccessDenial
    {
        None,
        AtmosphereNotEligible,
        NoAdjacentBase,
        NoSpaceBase,
        PlanetNotReachable,
        NotEntryBase
    }

    /// <summary>
    /// Requirement 0010: decides whether a faction may capture a base based on its owned bases.
    /// </summary>
    public static class CaptureAccessRules
    {
        public const int AdjacentSameTypeCount = 3;

        public static CaptureAccessDenial Evaluate(
            long factionId,
            CaptureBaseData target,
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet,
            Dictionary<string, List<string>> planetLinks
        ) {
            if (target == null || factionId == 0)
            {
                return CaptureAccessDenial.None;
            }

            basesPerPlanet = basesPerPlanet ?? new Dictionary<string, List<CaptureBaseData>>();
            var allBases = basesPerPlanet.Values.Where(list => list != null).SelectMany(list => list)
                .Where(b => b != null).ToList();
            var ownedBases = allBases.Where(b => b.CurrentOwningFaction == factionId).ToList();

            if (ownedBases.Count == 0)
            {
                return target.CaptureBaseType == CaptureBaseType.Atmosphere
                    ? CaptureAccessDenial.AtmosphereNotEligible
                    : CaptureAccessDenial.None;
            }

            var basesOnPlanet = allBases
                .Where(b => string.Equals(b.PlanetName, target.PlanetName, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var ownedOnPlanet = ownedBases.Where(b => basesOnPlanet.Contains(b)).ToList();
            if (ownedOnPlanet.Count > 0)
            {
                return ownedOnPlanet.Any(owned => IsAdjacent(owned, target, basesOnPlanet))
                    ? CaptureAccessDenial.None
                    : CaptureAccessDenial.NoAdjacentBase;
            }

            var spaceBasePlanets = ownedBases.Where(b => b.CaptureBaseType == CaptureBaseType.Space)
                .Select(b => b.PlanetName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (spaceBasePlanets.Count == 0)
            {
                return CaptureAccessDenial.NoSpaceBase;
            }

            if (!spaceBasePlanets.Any(source =>
                    PlanetLinkGraph.GetDestinations(planetLinks, source).Contains(target.PlanetName)))
            {
                return CaptureAccessDenial.PlanetNotReachable;
            }

            return target.CaptureBaseType == GetHighestAvailableType(basesOnPlanet)
                ? CaptureAccessDenial.None
                : CaptureAccessDenial.NotEntryBase;
        }

        private static CaptureBaseType GetHighestAvailableType(
            List<CaptureBaseData> basesOnPlanet
        ) {
            if (basesOnPlanet.Any(b => b.CaptureBaseType == CaptureBaseType.Space))
            {
                return CaptureBaseType.Space;
            }

            return basesOnPlanet.Any(b => b.CaptureBaseType == CaptureBaseType.Atmosphere)
                ? CaptureBaseType.Atmosphere
                : CaptureBaseType.Ground;
        }

        private static bool IsAdjacent(
            CaptureBaseData owned,
            CaptureBaseData target,
            List<CaptureBaseData> basesOnPlanet
        ) {
            if (ReferenceEquals(owned, target) || owned.BaseName == target.BaseName)
            {
                return true;
            }

            if (owned.CaptureBaseType != target.CaptureBaseType)
            {
                return AreAdjacentTypes(owned.CaptureBaseType, target.CaptureBaseType, basesOnPlanet);
            }

            return IsAmongNearestSameType(owned, target, basesOnPlanet);
        }

        private static bool AreAdjacentTypes(
            CaptureBaseType first,
            CaptureBaseType second,
            List<CaptureBaseData> basesOnPlanet
        ) {
            var availableTypes = new[]
                {
                    CaptureBaseType.Space,
                    CaptureBaseType.Atmosphere,
                    CaptureBaseType.Ground
                }
                .Where(type => basesOnPlanet.Any(b => b.CaptureBaseType == type))
                .ToList();
            var firstIndex = availableTypes.IndexOf(first);
            var secondIndex = availableTypes.IndexOf(second);
            return firstIndex >= 0 && secondIndex >= 0 && Math.Abs(firstIndex - secondIndex) == 1;
        }

        /// <summary>
        /// True if the two same-type bases of one planet are linked in the adjacency graph: either one is among
        /// the closest bases of that type to the other (requirement 0010).
        /// </summary>
        public static bool AreSameTypeNeighbors(
            CaptureBaseData first,
            CaptureBaseData second,
            List<CaptureBaseData> basesOnPlanet
        ) {
            if (first == null || second == null || first.CaptureBaseType != second.CaptureBaseType ||
                first.BaseName == second.BaseName)
            {
                return false;
            }

            return IsAmongNearestSameType(first, second, basesOnPlanet) ||
                   IsAmongNearestSameType(second, first, basesOnPlanet);
        }

        private static bool IsAmongNearestSameType(
            CaptureBaseData owned,
            CaptureBaseData target,
            List<CaptureBaseData> basesOnPlanet
        ) {
            var distances = basesOnPlanet
                .Where(b => b.CaptureBaseType == owned.CaptureBaseType &&
                            !ReferenceEquals(b, owned) && b.BaseName != owned.BaseName)
                .Select(b => (b.Position - owned.Position).Length())
                .OrderBy(distance => distance).ToList();
            if (distances.Count == 0)
            {
                return false;
            }

            var cutoff = distances[Math.Min(AdjacentSameTypeCount, distances.Count) - 1];
            return (target.Position - owned.Position).Length() <= cutoff;
        }
    }
}