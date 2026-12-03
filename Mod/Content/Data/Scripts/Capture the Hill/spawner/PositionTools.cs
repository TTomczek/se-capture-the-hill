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
            int desiredCount)
        {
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

        private static Vector3D FindMostDistantCandidate(
            Vector3D planetCenter,
            double planetRadius,
            List<Vector3D> placedPoints)
        {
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

        private static Vector3D CreateRandomUnitVector()
        {
            double y = NextRandomDouble() * 2.0 - 1.0;
            double angle = NextRandomDouble() * Math.PI * 2.0;
            double horizontalRadius = Math.Sqrt(1.0 - y * y);

            return new Vector3D(
                horizontalRadius * Math.Cos(angle),
                y,
                horizontalRadius * Math.Sin(angle));
        }

        private static double NextRandomDouble()
        {
            lock (RandomLock)
            {
                return RandomGenerator.NextDouble();
            }
        }

        public static Vector3D[] GetSurfaceOrientation(Vector3D surfacePoint, Vector3D planetCenter)
        {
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
        )
        {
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

        public static Vector3D AdjustPositionForGroundContact(CthPlanetInfo planetInfo, string prefabSubtypeId,
            Vector3D position, IDefinitionManagerProvider definitionManager)
        {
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