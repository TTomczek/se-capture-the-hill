using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner
{
    public static class PositionTools
    {
        private const int CandidateCount = 4096;
        private static readonly Random RandomGenerator = new Random();
        private static readonly object RandomLock = new object();

        public static List<Vector3D> GenerateMaxDistanceSurfacePoints(
            Vector3D planetCenter,
            double planetRadius,
            List<Vector3D> existingPoints,
            int desiredCount
        ) {
            List<Vector3D> result = new List<Vector3D>();

            if (existingPoints == null)
                existingPoints = new List<Vector3D>();

            if (desiredCount <= existingPoints.Count || desiredCount <= 0)
                return result;

            List<Vector3D> projectedExisting = existingPoints
                .Select(p => planetCenter + Vector3D.Normalize(p - planetCenter) * planetRadius)
                .ToList();

            List<Vector3D> placedPoints = new List<Vector3D>(projectedExisting);

            if (placedPoints.Count == 0 && desiredCount == 2)
            {
                Vector3D firstPoint = planetCenter + CreateRandomUnitVector() * planetRadius;
                result.Add(firstPoint);
                result.Add(planetCenter - (firstPoint - planetCenter));
                return result;
            }

            while (placedPoints.Count < desiredCount)
            {
                Vector3D candidate = placedPoints.Count == 0
                    ? planetCenter + CreateRandomUnitVector() * planetRadius
                    : FindMostDistantCandidate(planetCenter, planetRadius, placedPoints);

                result.Add(candidate);
                placedPoints.Add(candidate);
            }

            return result;
        }

        /// <summary>
        /// Places one point per entry of <paramref name="radii"/> on concentric spheres around the planet center,
        /// maximizing the minimum straight-line distance between all pairs of points.
        /// </summary>
        public static List<Vector3D> GenerateMaxMinDistancePoints(
            Vector3D planetCenter,
            IList<double> radii
        ) {
            var points = new List<Vector3D>();
            if (radii == null || radii.Count == 0)
                return points;

            points.Add(planetCenter + CreateRandomUnitVector() * radii[0]);
            for (var i = 1; i < radii.Count; i++)
            {
                points.Add(FindBestCandidate(planetCenter, radii[i], points));
            }

            // Re-place each point against all others to improve on the greedy result.
            for (var pass = 0; pass < 2 && points.Count > 1; pass++)
            {
                for (var i = 0; i < points.Count; i++)
                {
                    var others = new List<Vector3D>(points);
                    others.RemoveAt(i);
                    var candidate = FindBestCandidate(planetCenter, radii[i], others);
                    if (MinimumDistance(candidate, others) > MinimumDistance(points[i], others))
                        points[i] = candidate;
                }
            }

            return points;
        }

        private static Vector3D FindBestCandidate(
            Vector3D planetCenter,
            double radius,
            List<Vector3D> placedPoints
        ) {
            var best = planetCenter + CreateRandomUnitVector() * radius;
            var bestDistance = MinimumDistance(best, placedPoints);
            for (var i = 1; i < CandidateCount; i++)
            {
                var candidate = planetCenter + CreateRandomUnitVector() * radius;
                var distance = MinimumDistance(candidate, placedPoints);
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }

        private static double MinimumDistance(
            Vector3D point,
            List<Vector3D> others
        ) {
            var minimum = double.MaxValue;
            foreach (var other in others)
            {
                minimum = Math.Min(minimum, Vector3D.Distance(point, other));
            }

            return minimum;
        }

        /// <summary>
        /// Finds the largest radius along the direction at which natural gravity is still present.
        /// Returns a negative value when there is no gravity at the start radius or no boundary can be found.
        /// </summary>
        public static double FindGravityBoundaryRadius(
            Vector3D planetCenter,
            Vector3D direction,
            double startRadius,
            IApiGatewayProvider apiGateway
        ) {
            Func<double, bool> hasGravity = radius =>
                apiGateway.CalculateNaturalGravityAtPosition(planetCenter + direction * radius) > 0;

            if (startRadius <= 0 || !hasGravity(startRadius))
                return -1;

            double inside = startRadius;
            double outside = -1;
            double probe = startRadius;
            for (var i = 0; i < 64; i++)
            {
                probe *= 1.5;
                if (!hasGravity(probe))
                {
                    outside = probe;
                    break;
                }

                inside = probe;
            }

            if (outside < 0)
                return -1;

            while (outside - inside > 1)
            {
                var middle = (inside + outside) / 2;
                if (hasGravity(middle))
                    inside = middle;
                else
                    outside = middle;
            }

            return inside;
        }

        private static Vector3D FindMostDistantCandidate(
            Vector3D planetCenter,
            double planetRadius,
            List<Vector3D> placedPoints
        ) {
            Vector3D bestCandidate = planetCenter;
            double bestMinimumDistance = double.NegativeInfinity;

            for (int i = 0; i < CandidateCount; i++)
            {
                Vector3D candidate = planetCenter + CreateRandomUnitVector() * planetRadius;
                double minimumDistance = double.MaxValue;

                foreach (Vector3D placedPoint in placedPoints)
                {
                    minimumDistance = Math.Min(minimumDistance, Vector3D.Distance(candidate, placedPoint));
                }

                if (minimumDistance > bestMinimumDistance)
                {
                    bestMinimumDistance = minimumDistance;
                    bestCandidate = candidate;
                }
            }

            return bestCandidate;
        }

        private static Vector3D CreateRandomUnitVector() {
            double y = NextRandomDouble() * 2.0 - 1.0;
            double angle = NextRandomDouble() * Math.PI * 2.0;
            double horizontalRadius = Math.Sqrt(1.0 - y * y);

            return new Vector3D(
                horizontalRadius * Math.Cos(angle),
                y,
                horizontalRadius * Math.Sin(angle));
        }

        private static double NextRandomDouble() {
            lock (RandomLock)
            {
                return RandomGenerator.NextDouble();
            }
        }

        public static Vector3D[] GetSurfaceOrientation(
            Vector3D surfacePoint,
            Vector3D planetCenter
        ) {
            Vector3D up = Vector3D.Normalize(surfacePoint - planetCenter);

            Vector3D reference = Math.Abs(Vector3D.Dot(up, Vector3D.Up)) > 0.99
                ? Vector3D.Right
                : Vector3D.Up;

            Vector3D forward = Vector3D.Normalize(Vector3D.Cross(up, reference));
            Vector3D right = Vector3D.Normalize(Vector3D.Cross(forward, up));

            return new[]
            {
                forward,
                up,
                right
            };
        }

        public static Vector3D FindCorrectHeightForPositionForDesiredGravity(
            Vector3D surfacePoint,
            Vector3D planetCenter,
            double targetGravityG,
            IApiGatewayProvider apiGateway,
            double tolerance = 0.01f
        ) {
            if (targetGravityG < 0)
                return surfacePoint;

            // Gravitation nimmt radial nach außen ab, daher entlang der Oberflächennormale nach oben laufen.
            Vector3D up = Vector3D.Normalize(surfacePoint - planetCenter);

            Vector3D testPoint = surfacePoint;
            double gravityAtTestPoint = apiGateway.CalculateNaturalGravityAtPosition(testPoint) / 9.81;
            double altitude = 0;
            while (Math.Abs(gravityAtTestPoint - targetGravityG) > tolerance)
            {
                if (gravityAtTestPoint < targetGravityG) break;

                // Schrittweite wächst mit der Höhe, damit auch große Höhen effizient erreicht werden.
                double step = 1 + altitude * 0.5;
                altitude += step;
                testPoint += up * step;
                gravityAtTestPoint = apiGateway.CalculateNaturalGravityAtPosition(testPoint) / 9.81;
            }

            return testPoint;
        }

        public static Vector3D AdjustPositionForGroundContact(
            CthPlanetInfo planetInfo,
            string prefabSubtypeId,
            Vector3D position,
            IDefinitionManagerProvider definitionManager
        ) {
            if (planetInfo == null)
            {
                CthLogger.Warning("No planet found, cannot adjust position for ground contact.");
                return position;
            }

            var def = definitionManager.GetPrefabDefinition(prefabSubtypeId);
            if (def?.CubeGrids == null || def.CubeGrids.Count == 0)
            {
                CthLogger.Warning($"Prefab '{prefabSubtypeId}' not found or doesn't contain any grids.");
                return position;
            }

            // Wir verwenden das erste Grid als Referenz (bei Mehrfach-Grids nach Bedarf erweitern)
            var gridOb = def.CubeGrids[0];

            // Unterste Zellenlage (lokal, in Cell-Koordinaten) bestimmen:
            // MyObjectBuilder_CubeBlock.Min ist die minimale Zelle eines (ggf. mehrzelligen) Blocks.
            int minCellY = int.MaxValue;
            foreach (var b in gridOb.Cubes)
            {
                if (b.MinY < minCellY)
                    minCellY = b.MinY;
            }

            if (minCellY == int.MaxValue)
            {
                CthLogger.Warning($"Grid in prefab '{prefabSubtypeId}' has no blocks?");
                return position;
            }

            // Oberfläche und Normale anvisieren
            Vector3D surface = planetInfo.GetClosestPointOnSurface(position);

            return surface;
        }
    }
}