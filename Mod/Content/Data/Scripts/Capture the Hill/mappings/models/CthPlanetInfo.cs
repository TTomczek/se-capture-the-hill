using System;
using System.Collections.Generic;
using Sandbox.Game.Entities;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthPlanetInfo
    {
        public string Name { get; set; }
        public float Radius { get; set; }
        public Vector3D PlanetPosition { get; set; }
        public Func<Vector3D, Vector3D> GetClosestPointOnSurface { get; private set; }

        public CthPlanetInfo(string name, float radius, Vector3D planetPosition,
            Func<Vector3D, Vector3D> getClosestPointOnSurface = null)
        {
            Name = name;
            Radius = radius;
            PlanetPosition = planetPosition;
            GetClosestPointOnSurface = getClosestPointOnSurface;
        }

        public static CthPlanetInfo FromMyPlanet(MyPlanet planet)
        {
            if (planet == null)
            {
                return null;
            }

            string name = planet.Name;
            float radius = planet.MaximumRadius;
            Vector3D position = planet.PositionComp.GetPosition();

            return new CthPlanetInfo(name, radius, position, planet.GetClosestSurfacePointGlobal);
        }

        public static List<CthPlanetInfo> FromMyPlanets(List<MyPlanet> planets)
        {
            List<CthPlanetInfo> planetInfos = new List<CthPlanetInfo>();
            foreach (var planet in planets)
            {
                var planetInfo = FromMyPlanet(planet);
                if (planetInfo != null)
                {
                    planetInfos.Add(planetInfo);
                }
            }

            return planetInfos.FindAll(p => p != null);
        }

        public static List<CthPlanetInfo> FromIMyEntities(List<IMyEntity> entities)
        {
            List<CthPlanetInfo> planetInfos = new List<CthPlanetInfo>();
            foreach (var entity in entities)
            {
                var planet = entity as MyPlanet;
                if (planet != null)
                {
                    var planetInfo = FromMyPlanet(planet);
                    if (planetInfo != null)
                    {
                        planetInfos.Add(planetInfo);
                    }
                }
            }

            return planetInfos.FindAll(p => p != null);
        }
    }
}