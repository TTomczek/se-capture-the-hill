using System;
using System.Collections.Generic;
using System.Linq;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph
{
    /// <summary>
    /// Projects 3D positions onto a plane and normalizes them into the unit square so that a layer fills the
    /// panel. The aspect ratio of the projected point cloud is preserved.
    /// </summary>
    public static class GraphLayout
    {
        private const double Epsilon = 1e-6;

        /// <summary>
        /// Layout for the bases of one planet and type: the plane is tangent to the planet at the centroid of the
        /// bases, so the layout looks like the bases seen from above.
        /// </summary>
        public static List<Vector2> ProjectOnTangentPlane(
            IList<Vector3D> points,
            Vector3D planetCenter
        ) {
            if (points.Count == 0)
            {
                return new List<Vector2>();
            }

            var centroid = Centroid(points);
            var normal = centroid - planetCenter;
            if (normal.Length() < Epsilon)
            {
                normal = Vector3D.Up;
            }

            normal.Normalize();
            return Project(points, normal);
        }

        /// <summary>
        /// Layout for the solar system: the plane that drops the axis along which the planets vary the least.
        /// </summary>
        public static List<Vector2> ProjectDroppingFlattestAxis(
            IList<Vector3D> points
        ) {
            if (points.Count == 0)
            {
                return new List<Vector2>();
            }

            var extents = new[]
            {
                points.Max(p => p.X) - points.Min(p => p.X),
                points.Max(p => p.Y) - points.Min(p => p.Y),
                points.Max(p => p.Z) - points.Min(p => p.Z)
            };
            var flattest = Array.IndexOf(extents, extents.Min());
            var normal = flattest == 0 ? Vector3D.Right : flattest == 1 ? Vector3D.Up : Vector3D.Backward;
            return Project(points, normal);
        }

        public static List<Vector2> Project(
            IList<Vector3D> points,
            Vector3D normal
        ) {
            if (points.Count == 0)
            {
                return new List<Vector2>();
            }

            var reference = Math.Abs(Vector3D.Dot(normal, Vector3D.Up)) > 0.99 ? Vector3D.Right : Vector3D.Up;
            var u = Vector3D.Normalize(Vector3D.Cross(normal, reference));
            var v = Vector3D.Cross(normal, u);
            var centroid = Centroid(points);

            var planar = points.Select(p => new Vector2D(Vector3D.Dot(p - centroid, u), Vector3D.Dot(p - centroid, v)))
                .ToList();
            var minX = planar.Min(p => p.X);
            var maxX = planar.Max(p => p.X);
            var minY = planar.Min(p => p.Y);
            var maxY = planar.Max(p => p.Y);
            var span = Math.Max(maxX - minX, maxY - minY);
            if (span < Epsilon)
            {
                return points.Select(p => new Vector2(0.5f, 0.5f)).ToList();
            }

            var offsetX = (1 - (maxX - minX) / span) / 2;
            var offsetY = (1 - (maxY - minY) / span) / 2;
            return planar.Select(p => new Vector2(
                (float)(offsetX + (p.X - minX) / span),
                (float)(offsetY + (p.Y - minY) / span))).ToList();
        }

        private static Vector3D Centroid(
            IList<Vector3D> points
        ) {
            var sum = Vector3D.Zero;
            foreach (var point in points)
            {
                sum += point;
            }

            return sum / points.Count;
        }
    }
}