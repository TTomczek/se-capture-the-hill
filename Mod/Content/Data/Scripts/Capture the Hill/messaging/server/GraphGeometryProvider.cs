using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>
    /// Provides the planet geometry the capture graph clients need for the altitude based layer selection. The
    /// gravity boundary search is expensive and the planets do not move, so the result is computed once.
    /// </summary>
    public class GraphGeometryProvider
    {
        private readonly IApiGatewayProvider _apiGateway;
        private List<GraphPlanetGeometry> _geometry;

        public GraphGeometryProvider(
            IApiGatewayProvider apiGateway
        ) {
            _apiGateway = apiGateway;
        }

        public IList<GraphPlanetGeometry> GetGeometry() {
            if (_geometry != null)
            {
                return _geometry;
            }

            var geometry = new List<GraphPlanetGeometry>();
            foreach (var planet in _apiGateway.GetPlanets())
            {
                var boundary = PositionTools.FindGravityBoundaryRadius(planet.PlanetPosition, Vector3D.Up,
                    planet.Radius, _apiGateway);
                var thickness = planet.AtmosphereRadius - planet.Radius;
                geometry.Add(new GraphPlanetGeometry
                {
                    Name = planet.Name,
                    CenterX = planet.PlanetPosition.X,
                    CenterY = planet.PlanetPosition.Y,
                    CenterZ = planet.PlanetPosition.Z,
                    Radius = planet.Radius,
                    SpaceBaseHeight = boundary > 0 ? boundary - planet.Radius : 0,
                    AtmosphereBaseHeight = thickness >= CaptureBaseSpawner.MinimumAtmosphereThicknessForBases
                        ? thickness * CaptureBaseSpawner.NominalAtmosphereBaseFraction
                        : 0
                });
            }

            if (geometry.Count == 0)
            {
                CthLogger.Warning("No planets found for the capture graph geometry, will retry on next request.");
                return geometry;
            }

            _geometry = geometry;
            return _geometry;
        }
    }
}